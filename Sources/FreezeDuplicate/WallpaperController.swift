import AppKit
import ImageIO
import UniformTypeIdentifiers

@MainActor
final class WallpaperController {
    struct Snapshot {
        let originalURL: URL?
        let originalOptions: [NSWorkspace.DesktopImageOptionKey: Any]
        let tempURL: URL
    }

    private var snapshotsByDisplayID: [CGDirectDisplayID: Snapshot] = [:]

    func applyFrozenWallpaper(displayID: CGDirectDisplayID, image: CGImage) {
        guard let screen = ScreenLookup.screen(for: displayID) else { return }

        let workspace = NSWorkspace.shared
        let originalURL = workspace.desktopImageURL(for: screen)
        let originalOptions = workspace.desktopImageOptions(for: screen) ?? [:]

        do {
            let tempURL = try writePNGTemp(image: image)
            try workspace.setDesktopImageURL(tempURL, for: screen, options: originalOptions)
            snapshotsByDisplayID[displayID] = Snapshot(
                originalURL: originalURL,
                originalOptions: originalOptions,
                tempURL: tempURL
            )
        } catch {
            // Best-effort. If this fails, locking still works, just without wallpaper trick.
        }
    }

    func restore(displayID: CGDirectDisplayID) {
        guard let snapshot = snapshotsByDisplayID.removeValue(forKey: displayID) else { return }
        defer {
            try? FileManager.default.removeItem(at: snapshot.tempURL)
        }

        guard let screen = ScreenLookup.screen(for: displayID) else { return }
        let workspace = NSWorkspace.shared

        do {
            if let originalURL = snapshot.originalURL {
                try workspace.setDesktopImageURL(originalURL, for: screen, options: snapshot.originalOptions)
            }
        } catch {
            // Best-effort.
        }
    }

    func restoreAll() {
        for displayID in Array(snapshotsByDisplayID.keys) {
            restore(displayID: displayID)
        }
    }

    private func writePNGTemp(image: CGImage) throws -> URL {
        let url = FileManager.default.temporaryDirectory
            .appendingPathComponent("FreezeDuplicate-\(UUID().uuidString).png")

        guard let destination = CGImageDestinationCreateWithURL(
            url as CFURL,
            UTType.png.identifier as CFString,
            1,
            nil
        ) else {
            throw WallpaperError.cannotCreateDestination
        }

        CGImageDestinationAddImage(destination, image, nil)
        guard CGImageDestinationFinalize(destination) else {
            throw WallpaperError.cannotFinalizeImage
        }
        return url
    }
}

enum WallpaperError: Error {
    case cannotCreateDestination
    case cannotFinalizeImage
}
