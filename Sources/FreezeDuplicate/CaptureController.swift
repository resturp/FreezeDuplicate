import AVFoundation
import CoreImage
import ScreenCaptureKit

@MainActor
final class CaptureController: NSObject {
    var onFrame: ((CGImage) -> Void)?

    private(set) var isFrozen = false
    var lastFrozenImage: CGImage? { lastImage }
    private var stream: SCStream?
    private var streamOutput: StreamOutput?
    private var lastImage: CGImage?
    private var currentDisplayID: CGDirectDisplayID?

    func startCapturing(displayID: CGDirectDisplayID) async throws {
        currentDisplayID = displayID
        isFrozen = false

        let content = try await SCShareableContent.excludingDesktopWindows(false, onScreenWindowsOnly: true)
        guard let display = content.displays.first(where: { $0.displayID == displayID }) ?? content.displays.first else {
            throw CaptureError.noDisplayAvailable
        }

        let filter = SCContentFilter(display: display, excludingWindows: [])

        let config = SCStreamConfiguration()
        config.queueDepth = 5
        config.minimumFrameInterval = CMTime(value: 1, timescale: 30)
        config.showsCursor = true
        config.scalesToFit = true
        config.capturesAudio = false

        let stream = SCStream(filter: filter, configuration: config, delegate: nil)
        let output = StreamOutput { [weak self] image in
            guard let self else { return }
            self.lastImage = image
            self.onFrame?(image)
        }

        try stream.addStreamOutput(output, type: .screen, sampleHandlerQueue: output.queue)
        self.streamOutput = output
        self.stream = stream

        do {
            try await stream.startCapture()
        } catch {
            self.stream = nil
            self.streamOutput = nil
            throw error
        }
    }

    func stop() async {
        isFrozen = false
        await stopStream()
        lastImage = nil
        currentDisplayID = nil
    }

    func freeze() async {
        isFrozen = true
        await stopStream()
        if let lastImage {
            onFrame?(lastImage)
        }
    }

    func unfreeze() async throws {
        guard isFrozen else { return }
        isFrozen = false
        guard let id = currentDisplayID else { throw CaptureError.notStarted }
        try await startCapturing(displayID: id)
    }

    private func stopStream() async {
        guard let stream else { return }
        do {
            try await stream.stopCapture()
        } catch {
            // Ignore: we're tearing down anyway.
        }
        self.stream = nil
        self.streamOutput = nil
    }
}

enum CaptureError: LocalizedError {
    case noDisplayAvailable
    case notStarted

    var errorDescription: String? {
        switch self {
        case .noDisplayAvailable:
            return "Geen scherm beschikbaar om te capturen."
        case .notStarted:
            return "Capture is niet gestart."
        }
    }
}

final class StreamOutput: NSObject, SCStreamOutput {
    let queue = DispatchQueue(label: "FreezeDuplicate.StreamOutput")
    private let onImage: (CGImage) -> Void
    private let ciContext = CIContext(options: [
        .cacheIntermediates: true
    ])

    init(onImage: @escaping (CGImage) -> Void) {
        self.onImage = onImage
    }

    func stream(_ stream: SCStream, didOutputSampleBuffer sampleBuffer: CMSampleBuffer, of type: SCStreamOutputType) {
        guard type == .screen else { return }
        guard let pixelBuffer = sampleBuffer.imageBuffer else { return }

        let ciImage = CIImage(cvPixelBuffer: pixelBuffer)
        let rect = ciImage.extent
        guard let cgImage = ciContext.createCGImage(ciImage, from: rect) else { return }

        DispatchQueue.main.async { [onImage] in
            onImage(cgImage)
        }
    }
}
