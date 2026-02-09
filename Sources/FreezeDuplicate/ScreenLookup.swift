import AppKit

enum ScreenLookup {
    static func screen(for displayID: CGDirectDisplayID) -> NSScreen? {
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

