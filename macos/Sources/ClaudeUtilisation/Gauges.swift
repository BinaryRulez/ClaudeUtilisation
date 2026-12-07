import AppKit
import ClaudeUtilisationCore

/// Shared painting of usage gauges and time bars (menu bar icon and detail popup), same colours as Windows.
enum Gauges {
    static let green = NSColor(srgbRed: 0 / 255, green: 200 / 255, blue: 70 / 255, alpha: 1)
    static let yellow = NSColor(srgbRed: 255 / 255, green: 210 / 255, blue: 0, alpha: 1)
    static let red = NSColor(srgbRed: 235 / 255, green: 30 / 255, blue: 30 / 255, alpha: 1)
    static let gaugeBackground = NSColor(srgbRed: 45 / 255, green: 45 / 255, blue: 48 / 255, alpha: 1)
    static let navy = NSColor(srgbRed: 10 / 255, green: 28 / 255, blue: 72 / 255, alpha: 1)
    static let lightBlue = NSColor(srgbRed: 125 / 255, green: 200 / 255, blue: 255 / 255, alpha: 1)

    private static let gradient = NSGradient(colors: [green, yellow, red], atLocations: [0, 0.5, 1], colorSpace: .sRGB)!

    /// Usage gauge: green → yellow → red gradient spanning the WHOLE bar (bottom/left always green,
    /// top/right always red); only the used part is painted. `r` is in pixels when `pixelLength` is used.
    static func drawUsage(_ r: NSRect, percent: Double?, vertical: Bool, background: NSColor) {
        background.setFill()
        r.fill()
        guard let p = percent, r.width > 0, r.height > 0 else { return }
        let length = Int(vertical ? r.height : r.width)
        let n = CGFloat(IconLayout.fill(length, p / 100, atLeastOneIfPositive: true))
        guard n > 0 else { return }
        let fill = vertical ? NSRect(x: r.minX, y: r.minY, width: r.width, height: n)
                            : NSRect(x: r.minX, y: r.minY, width: n, height: r.height)
        NSGraphicsContext.saveGraphicsState()
        NSBezierPath(rect: fill).addClip()
        // Drawn over the whole bar so the colours stay anchored: bottom green, top red.
        gradient.draw(in: r, angle: vertical ? 90 : 0)
        NSGraphicsContext.restoreGraphicsState()
    }

    /// Time bar: solid light blue on navy, full just before a reset, empty right after.
    static func drawTime(_ r: NSRect, fraction: Double?, vertical: Bool) {
        navy.setFill()
        r.fill()
        guard let f = fraction, r.width > 0, r.height > 0 else { return }
        let n = CGFloat(IconLayout.fill(Int(vertical ? r.height : r.width), f, atLeastOneIfPositive: false))
        guard n > 0 else { return }
        lightBlue.setFill()
        (vertical ? NSRect(x: r.minX, y: r.minY, width: r.width, height: n)
                  : NSRect(x: r.minX, y: r.minY, width: n, height: r.height)).fill()
    }
}

/// Draws the five-column menu bar icon at pixel precision (Retina: 2 pixels per point).
enum IconRenderer {
    /// Square icon, in points; the menu bar is 22 pt high (24 pt on notched Macs).
    static let pointSize: CGFloat = 18

    static func image(_ state: IconState, scale: CGFloat) -> NSImage {
        let px = max(8, Int((pointSize * scale).rounded()))
        let rep = bitmap(state, pixels: px)
        let img = NSImage(size: NSSize(width: pointSize, height: pointSize))
        img.addRepresentation(rep)
        img.isTemplate = false
        return img
    }

    static func bitmap(_ s: IconState, pixels px: Int) -> NSBitmapImageRep {
        let rep = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: px, pixelsHigh: px, bitsPerSample: 8,
                                   samplesPerPixel: 4, hasAlpha: true, isPlanar: false,
                                   colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)!
        rep.size = NSSize(width: pointSize, height: pointSize)
        NSGraphicsContext.saveGraphicsState()
        let ctx = NSGraphicsContext(bitmapImageRep: rep)!
        NSGraphicsContext.current = ctx
        ctx.shouldAntialias = false
        // Work in pixels.
        ctx.cgContext.scaleBy(x: pointSize / CGFloat(px), y: pointSize / CGFloat(px))
        let h = CGFloat(px)
        let l = IconLayout(width: px)
        Gauges.drawTime(NSRect(x: 0, y: 0, width: CGFloat(l.sessionTimeWidth), height: h), fraction: s.sessionTime, vertical: true)
        Gauges.drawUsage(NSRect(x: CGFloat(l.b1), y: 0, width: CGFloat(l.sessionGaugeWidth), height: h),
                         percent: s.sessionPercent, vertical: true, background: Gauges.gaugeBackground)
        NSColor.black.setFill()
        NSRect(x: CGFloat(l.b2), y: 0, width: CGFloat(IconLayout.separatorWidth), height: h).fill()
        Gauges.drawUsage(NSRect(x: CGFloat(l.b3), y: 0, width: CGFloat(l.weekGaugeWidth), height: h),
                         percent: s.weekPercent, vertical: true, background: Gauges.gaugeBackground)
        Gauges.drawTime(NSRect(x: CGFloat(l.b4), y: 0, width: CGFloat(l.weekTimeWidth), height: h), fraction: s.weekTime, vertical: true)

        if !s.hasData {
            ctx.shouldAntialias = true
            let font = NSFont.boldSystemFont(ofSize: h * 0.75)
            let attrs: [NSAttributedString.Key: Any] = [.font: font, .foregroundColor: NSColor.orange]
            let q = NSAttributedString(string: "?", attributes: attrs)
            let sz = q.size()
            q.draw(at: NSPoint(x: (h - sz.width) / 2, y: (h - sz.height) / 2))
        }
        NSGraphicsContext.restoreGraphicsState()
        return rep
    }

    static func png(_ s: IconState, pixels: Int) -> Data? {
        bitmap(s, pixels: pixels).representation(using: .png, properties: [:])
    }
}
