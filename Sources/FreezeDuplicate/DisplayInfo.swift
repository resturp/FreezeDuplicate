import AppKit

struct DisplayInfo: Hashable {
    let displayID: CGDirectDisplayID
    let localizedName: String
    let isMain: Bool

    var menuTitle: String {
        if isMain {
            return "\(localizedName) (Main)"
        }
        return localizedName
    }

    static var all: [DisplayInfo] {
        NSScreen.screens.compactMap { screen in
            guard
                let number = screen.deviceDescription[NSDeviceDescriptionKey("NSScreenNumber")] as? NSNumber
            else {
                return nil
            }

            let id = CGDirectDisplayID(number.uint32Value)
            return DisplayInfo(displayID: id, localizedName: screen.localizedName, isMain: screen == NSScreen.main)
        }
    }
}

