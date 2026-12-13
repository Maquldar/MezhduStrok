import Foundation
import PDFKit
import Vision
let a = CommandLine.arguments
let d = PDFDocument(url: URL(fileURLWithPath: a[1]))!
FileManager.default.createFile(atPath: a[2], contents: nil)
let h = FileHandle(forWritingAtPath: a[2])!
for i in 0..<d.pageCount {
    autoreleasepool {
        let p = d.page(at: i)!
        let box = p.bounds(for: .mediaBox)
        let s = 2000.0 / max(box.width, box.height)
        let w = Int(box.width * s), ht = Int(box.height * s)
        let ctx = CGContext(data: nil, width: w, height: ht, bitsPerComponent: 8, bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!
        ctx.setFillColor(CGColor(red: 1, green: 1, blue: 1, alpha: 1)); ctx.fill(CGRect(x: 0, y: 0, width: w, height: ht))
        ctx.scaleBy(x: s, y: s)
        p.draw(with: .mediaBox, to: ctx)
        let req = VNRecognizeTextRequest()
        req.recognitionLevel = .accurate
        req.recognitionLanguages = ["en-US"]
        try? VNImageRequestHandler(cgImage: ctx.makeImage()!, options: [:]).perform([req])
        var out = ""
        for o in req.results ?? [] {
            let b = o.boundingBox
            out += String(format: "%d\t%.4f\t%.4f\t%.4f\t%.4f\t", i + 1, b.minX, 1 - b.maxY, b.width, b.height) + o.topCandidates(1)[0].string + "\n"
        }
        h.write(out.data(using: .utf8)!)
    }
}
print("done", d.pageCount)
