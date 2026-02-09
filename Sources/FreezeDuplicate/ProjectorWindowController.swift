import AppKit

@MainActor
final class ProjectorWindowController {
    private var window: NSWindow?
    private let imageLayer = CALayer()
    private let rootLayer = CALayer()
    private let errorField = NSTextField(labelWithString: "")

    var isVisible: Bool {
        window?.isVisible ?? false
    }

    func show(onDisplayWithID displayID: CGDirectDisplayID) {
        guard let screen = screenForDisplayID(displayID) else { return }
        if window == nil {
            window = makeWindow(on: screen)
        }
        moveToScreen(screen)
        window?.makeKeyAndOrderFront(nil)
    }

    func hide() {
        window?.orderOut(nil)
    }

    func moveToDisplay(withID displayID: CGDirectDisplayID?) {
        guard let displayID, let screen = screenForDisplayID(displayID) else { return }
        if window == nil {
            window = makeWindow(on: screen)
        }
        moveToScreen(screen)
    }

    func setImage(_ image: CGImage) {
        guard window != nil else { return }
        errorField.stringValue = ""
        imageLayer.contents = image
    }

    func showError(message: String) {
        errorField.stringValue = message
    }

    private func makeWindow(on screen: NSScreen) -> NSWindow {
        let win = NSWindow(
            contentRect: screen.frame,
            styleMask: [.borderless],
            backing: .buffered,
            defer: false,
            screen: screen
        )

        win.isOpaque = true
        win.backgroundColor = .black
        win.level = .mainMenu + 2
        win.collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .ignoresCycle]
        win.ignoresMouseEvents = true

        let view = NSView(frame: screen.frame)
        view.wantsLayer = true
        view.layer = rootLayer

        rootLayer.backgroundColor = NSColor.black.cgColor

        imageLayer.contentsGravity = .resizeAspect
        imageLayer.frame = rootLayer.bounds
        imageLayer.autoresizingMask = [.layerWidthSizable, .layerHeightSizable]
        rootLayer.addSublayer(imageLayer)

        errorField.textColor = .white
        errorField.font = .systemFont(ofSize: 18, weight: .semibold)
        errorField.backgroundColor = .clear
        errorField.alignment = .center
        errorField.lineBreakMode = .byWordWrapping
        errorField.maximumNumberOfLines = 0
        errorField.translatesAutoresizingMaskIntoConstraints = false

        view.addSubview(errorField)
        NSLayoutConstraint.activate([
            errorField.centerXAnchor.constraint(equalTo: view.centerXAnchor),
            errorField.centerYAnchor.constraint(equalTo: view.centerYAnchor),
            errorField.widthAnchor.constraint(lessThanOrEqualTo: view.widthAnchor, multiplier: 0.9)
        ])

        win.contentView = view
        return win
    }

    private func moveToScreen(_ screen: NSScreen) {
        guard let window else { return }
        window.setFrame(screen.frame, display: true)
    }

    private func screenForDisplayID(_ displayID: CGDirectDisplayID) -> NSScreen? {
        NSScreen.screens.first { screen in
            guard
                let number = screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber
            else {
                return false
            }
            return CGDirectDisplayID(number.uint32Value) == displayID
        }
    }
}

