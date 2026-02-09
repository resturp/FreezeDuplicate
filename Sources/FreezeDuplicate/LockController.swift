import Foundation

enum LockController {
    static func lockScreen() {
        let path = "/System/Library/CoreServices/Menu Extras/User.menu/Contents/Resources/CGSession"
        guard FileManager.default.isExecutableFile(atPath: path) else { return }

        let task = Process()
        task.executableURL = URL(fileURLWithPath: path)
        task.arguments = ["-suspend"]
        do {
            try task.run()
        } catch {
            // Best-effort.
        }
    }
}

