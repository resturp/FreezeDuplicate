import AppKit

@MainActor
final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private let statusItem = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
    private let projectorWindowController = ProjectorWindowController()
    private let captureController = CaptureController()
    private let hotKeyManager = HotKeyManager()
    private let wallpaperController = WallpaperController()

    private var destinationDisplayID: CGDirectDisplayID?

    private var isProjecting: Bool {
        projectorWindowController.isVisible
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        if let button = statusItem.button {
            button.image = NSImage(systemSymbolName: "snowflake", accessibilityDescription: "FreezeDuplicate")
        }

        let menu = NSMenu()
        menu.delegate = self
        statusItem.menu = menu

        NotificationCenter.default.addObserver(
            self,
            selector: #selector(screensDidChange),
            name: NSApplication.didChangeScreenParametersNotification,
            object: nil
        )

        DistributedNotificationCenter.default().addObserver(
            self,
            selector: #selector(screenUnlocked),
            name: Notification.Name("com.apple.screenIsUnlocked"),
            object: nil
        )
        NotificationCenter.default.addObserver(
            self,
            selector: #selector(screenUnlocked),
            name: NSWorkspace.sessionDidBecomeActiveNotification,
            object: nil
        )

        captureController.onFrame = { [weak self] image in
            self?.projectorWindowController.setImage(image)
        }

        registerHotKeys()
        ensureDefaultDestination()
        rebuildMenu()
    }

    func applicationWillTerminate(_ notification: Notification) {
        wallpaperController.restoreAll()
    }

    func menuWillOpen(_ menu: NSMenu) {
        rebuildMenu()
    }

    @objc private func screensDidChange() {
        ensureDefaultDestination()
        if isProjecting {
            projectorWindowController.moveToDisplay(withID: destinationDisplayID)
        }
        rebuildMenu()
    }

    private func ensureDefaultDestination() {
        if let id = destinationDisplayID, DisplayInfo.all.contains(where: { $0.displayID == id }) {
            return
        }
        let screens = DisplayInfo.all
        if let external = screens.first(where: { !$0.isMain }) {
            destinationDisplayID = external.displayID
        } else {
            destinationDisplayID = screens.first?.displayID
        }
    }

    private func registerHotKeys() {
        hotKeyManager.register(keyCode: HotKeyKeyCode.f, modifiers: [.command, .shift], id: 1) { [weak self] in
            self?.toggleFreeze()
        }
        hotKeyManager.register(keyCode: HotKeyKeyCode.s, modifiers: [.command, .shift], id: 2) { [weak self] in
            self?.toggleProjection()
        }
    }

    private func rebuildMenu() {
        guard let menu = statusItem.menu else { return }
        menu.removeAllItems()

        let projectingTitle = isProjecting ? "Stop Projectie" : "Start Projectie"
        let projectingItem = NSMenuItem(title: projectingTitle, action: #selector(toggleProjectionFromMenu), keyEquivalent: "s")
        projectingItem.keyEquivalentModifierMask = [.command, .shift]
        menu.addItem(projectingItem)

        let freezeTitle = captureController.isFrozen ? "Unfreeze" : "Freeze"
        let freezeItem = NSMenuItem(title: freezeTitle, action: #selector(toggleFreezeFromMenu), keyEquivalent: "f")
        freezeItem.keyEquivalentModifierMask = [.command, .shift]
        freezeItem.isEnabled = isProjecting
        menu.addItem(freezeItem)

        menu.addItem(.separator())

        let displaysItem = NSMenuItem(title: "Projecteer Naar", action: nil, keyEquivalent: "")
        let displaysMenu = NSMenu()
        for info in DisplayInfo.all {
            let item = NSMenuItem(
                title: info.menuTitle,
                action: #selector(selectDestinationDisplay(_:)),
                keyEquivalent: ""
            )
            item.representedObject = info.displayID as NSNumber
            item.state = (info.displayID == destinationDisplayID) ? .on : .off
            displaysMenu.addItem(item)
        }
        displaysItem.submenu = displaysMenu
        menu.addItem(displaysItem)

        menu.addItem(.separator())

        let quitItem = NSMenuItem(title: "Quit", action: #selector(quit), keyEquivalent: "q")
        quitItem.keyEquivalentModifierMask = [.command]
        menu.addItem(quitItem)
    }

    @objc private func toggleProjectionFromMenu() {
        toggleProjection()
    }

    private func toggleProjection() {
        if isProjecting {
            Task { @MainActor in
                await captureController.stop()
                projectorWindowController.hide()
                rebuildMenu()
            }
            return
        }

        guard let destinationDisplayID else { return }
        projectorWindowController.show(onDisplayWithID: destinationDisplayID)

        Task { @MainActor in
            do {
                try await captureController.startCapturing(displayID: CGMainDisplayID())
            } catch {
                projectorWindowController.showError(message: "Starten mislukt: \(error.localizedDescription)")
                projectorWindowController.hide()
            }
            rebuildMenu()
        }
    }

    @objc private func toggleFreezeFromMenu() {
        toggleFreeze()
    }

    private func toggleFreeze() {
        guard isProjecting else { return }
        Task { @MainActor in
            if captureController.isFrozen {
                do {
                    try await captureController.unfreeze()
                } catch {
                    projectorWindowController.showError(message: "Unfreeze mislukt: \(error.localizedDescription)")
                }
            } else {
                freezeAndLock()
            }
            rebuildMenu()
        }
    }

    private func freezeAndLock() {
        Task { @MainActor in
            if isProjecting, !captureController.isFrozen {
                await captureController.freeze()
            }

            if let destinationDisplayID, let frozen = captureController.lastFrozenImage {
                wallpaperController.applyFrozenWallpaper(displayID: destinationDisplayID, image: frozen)
            }
            LockController.lockScreen()
            rebuildMenu()
        }
    }

    @objc private func screenUnlocked() {
        wallpaperController.restoreAll()
    }

    @objc private func selectDestinationDisplay(_ sender: NSMenuItem) {
        guard let num = sender.representedObject as? NSNumber else { return }
        destinationDisplayID = CGDirectDisplayID(num.uint32Value)
        projectorWindowController.moveToDisplay(withID: destinationDisplayID)
        rebuildMenu()
    }

    @objc private func quit() {
        NSApplication.shared.terminate(nil)
    }
}
