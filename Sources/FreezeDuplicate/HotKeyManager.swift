import Carbon

struct HotKeyModifiers: OptionSet {
    let rawValue: UInt32

    static let command = HotKeyModifiers(rawValue: UInt32(cmdKey))
    static let shift = HotKeyModifiers(rawValue: UInt32(shiftKey))
    static let option = HotKeyModifiers(rawValue: UInt32(optionKey))
    static let control = HotKeyModifiers(rawValue: UInt32(controlKey))
}

enum HotKeyKeyCode {
    static let f: UInt32 = 3   // kVK_ANSI_F
    static let s: UInt32 = 1   // kVK_ANSI_S
}

final class HotKeyManager {
    private var hotKeys: [UInt32: EventHotKeyRef] = [:]
    private var handlers: [UInt32: () -> Void] = [:]
    private var eventHandlerInstalled = false

    func register(keyCode: UInt32, modifiers: HotKeyModifiers, id: UInt32, handler: @escaping () -> Void) {
        installEventHandlerIfNeeded()

        let hotKeyID = EventHotKeyID(signature: OSType(0x46444B59), id: id) // "FDKY"
        var ref: EventHotKeyRef?

        let status = RegisterEventHotKey(
            keyCode,
            modifiers.rawValue,
            hotKeyID,
            GetApplicationEventTarget(),
            0,
            &ref
        )

        guard status == noErr, let ref else { return }
        hotKeys[id] = ref
        handlers[id] = handler
    }

    private func installEventHandlerIfNeeded() {
        guard !eventHandlerInstalled else { return }
        eventHandlerInstalled = true

        let spec = EventTypeSpec(eventClass: OSType(kEventClassKeyboard), eventKind: UInt32(kEventHotKeyPressed))
        let selfPtr = Unmanaged.passUnretained(self).toOpaque()

        InstallEventHandler(
            GetApplicationEventTarget(),
            { _, eventRef, userData -> OSStatus in
                guard let userData else { return noErr }
                let manager = Unmanaged<HotKeyManager>.fromOpaque(userData).takeUnretainedValue()

                var hotKeyID = EventHotKeyID()
                let status = GetEventParameter(
                    eventRef,
                    EventParamName(kEventParamDirectObject),
                    EventParamType(typeEventHotKeyID),
                    nil,
                    MemoryLayout<EventHotKeyID>.size,
                    nil,
                    &hotKeyID
                )

                guard status == noErr else { return noErr }
                manager.handlers[hotKeyID.id]?()
                return noErr
            },
            1,
            [spec],
            selfPtr,
            nil
        )
    }
}
