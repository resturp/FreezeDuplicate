// swift-tools-version: 5.9
import PackageDescription

let package = Package(
    name: "FreezeDuplicate",
    platforms: [
        .macOS(.v13)
    ],
    products: [
        .executable(name: "FreezeDuplicate", targets: ["FreezeDuplicate"])
    ],
    targets: [
        .executableTarget(
            name: "FreezeDuplicate",
            linkerSettings: [
                .linkedFramework("AppKit"),
                .linkedFramework("ScreenCaptureKit"),
                .linkedFramework("AVFoundation"),
                .linkedFramework("CoreMedia"),
                .linkedFramework("CoreVideo"),
                .linkedFramework("CoreImage"),
                .linkedFramework("Carbon")
            ]
        )
    ]
)

