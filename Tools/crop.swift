import Foundation
import PDFKit
import AppKit
// crop <book.pdf> <regions.tsv> <dir>: вырезает картинки задач из личного экземпляра книги.
let a = CommandLine.arguments
let d = PDFDocument(url: URL(fileURLWithPath: a[1]))!
var cache: [Int: CGImage] = [:]
for line in try! String(contentsOfFile: a[2], encoding: .utf8).split(separator: "\n") {
    let f = line.split(separator: "\t").map(String.init)
    let n = Int(f[1])!
    if cache[n] == nil {
        let p = d.page(at: n - 1)!, box = p.bounds(for: .mediaBox)
        let s = 2000.0 / max(box.width, box.height)
        let w = Int(box.width * s), h = Int(box.height * s)
        let ctx = CGContext(data: nil, width: w, height: h, bitsPerComponent: 8, bytesPerRow: 0, space: CGColorSpaceCreateDeviceRGB(), bitmapInfo: CGImageAlphaInfo.noneSkipLast.rawValue)!
        ctx.setFillColor(CGColor(red: 1, green: 1, blue: 1, alpha: 1)); ctx.fill(CGRect(x: 0, y: 0, width: w, height: h))
        ctx.scaleBy(x: s, y: s); p.draw(with: .mediaBox, to: ctx)
        cache[n] = ctx.makeImage()!
    }
    let img = cache[n]!
    let r = CGRect(x: Double(f[2])! * Double(img.width), y: Double(f[3])! * Double(img.height), width: Double(f[4])! * Double(img.width), height: Double(f[5])! * Double(img.height))
    let rep = NSBitmapImageRep(cgImage: img.cropping(to: r)!)
    try! rep.representation(using: .jpeg, properties: [.compressionFactor: 0.8])!.write(to: URL(fileURLWithPath: "\(a[3])/\(f[0]).jpg"))
}
