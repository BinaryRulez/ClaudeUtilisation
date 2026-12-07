import AppKit
import ClaudeUtilisationCore

/// The hover popup: a borderless, non-activating panel under the menu bar icon.
final class DetailPopup {
    private let panel: NSPanel
    private let view = PopupView()

    init() {
        panel = NSPanel(contentRect: NSRect(x: 0, y: 0, width: 420, height: 100),
                        styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: true)
        panel.isFloatingPanel = true
        panel.level = .popUpMenu
        panel.hasShadow = true
        panel.isOpaque = false
        panel.backgroundColor = .clear
        panel.ignoresMouseEvents = true
        panel.collectionBehavior = [.canJoinAllSpaces, .transient, .ignoresCycle]
        panel.contentView = view
    }

    var isVisible: Bool { panel.isVisible }

    func hide() { panel.orderOut(nil) }

    /// Shows the rows under `anchor` (the icon's frame in screen coordinates).
    func show(title: String, rows: [PopupRow], below anchor: NSRect) {
        view.title = title
        view.rows = rows
        let size = view.fittingSizeForContent()
        let screen = NSScreen.screens.first { $0.frame.intersects(anchor) } ?? NSScreen.main
        let visible = screen?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1440, height: 900)
        var x = anchor.midX - size.width / 2
        x = min(max(x, visible.minX + 4), visible.maxX - size.width - 4)
        let y = anchor.minY - size.height - 4
        panel.setFrame(NSRect(x: x, y: y, width: size.width, height: size.height), display: true)
        view.needsDisplay = true
        panel.orderFrontRegardless()
    }
}

private final class PopupView: NSView {
    var title = ""
    var rows: [PopupRow] = []

    private let width: CGFloat = 420
    private let pad: CGFloat = 14
    private let titleFont = NSFont.boldSystemFont(ofSize: 14)
    private let rowTitleFont = NSFont.systemFont(ofSize: 12, weight: .semibold)
    private let textFont = NSFont.systemFont(ofSize: 11)

    override var isFlipped: Bool { true }

    private func height(_ r: PopupRow) -> CGFloat {
        switch r.kind {
        case .usageBar, .timeBar: return 16 + 12 + 4 + 15 + 8
        case .separator: return 9
        case .text, .errorText: return textHeight(r.title) + 4
        }
    }

    private func textHeight(_ s: String) -> CGFloat {
        let rect = (s as NSString).boundingRect(with: NSSize(width: width - 2 * pad, height: 1000),
                                                options: [.usesLineFragmentOrigin], attributes: [.font: textFont])
        return ceil(rect.height)
    }

    func fittingSizeForContent() -> NSSize {
        let h = pad + 22 + rows.reduce(0) { $0 + height($1) } + pad - 4
        return NSSize(width: width, height: h)
    }

    override func draw(_ dirtyRect: NSRect) {
        let bg = NSBezierPath(roundedRect: bounds, xRadius: 10, yRadius: 10)
        NSColor.windowBackgroundColor.withAlphaComponent(0.97).setFill()
        bg.fill()
        NSColor.separatorColor.setStroke()
        bg.stroke()

        var y = pad
        (title as NSString).draw(at: NSPoint(x: pad, y: y), withAttributes: [.font: titleFont, .foregroundColor: NSColor.labelColor])
        y += 22
        let inner = width - 2 * pad
        for r in rows {
            switch r.kind {
            case .usageBar, .timeBar:
                let pct = r.percent.map { Formatting.percent($0) } ?? "—"
                (r.title as NSString).draw(at: NSPoint(x: pad, y: y), withAttributes: [.font: rowTitleFont, .foregroundColor: NSColor.labelColor])
                let pctAttrs: [NSAttributedString.Key: Any] = [.font: rowTitleFont, .foregroundColor: NSColor.labelColor]
                let pw = (pct as NSString).size(withAttributes: pctAttrs).width
                (pct as NSString).draw(at: NSPoint(x: width - pad - pw, y: y), withAttributes: pctAttrs)
                y += 16
                let bar = NSRect(x: pad, y: y, width: inner, height: 12)
                NSGraphicsContext.saveGraphicsState()
                NSBezierPath(roundedRect: bar, xRadius: 3, yRadius: 3).addClip()
                if r.kind == .usageBar {
                    Gauges.drawUsage(bar, percent: r.percent, vertical: false, background: NSColor.quaternaryLabelColor)
                } else {
                    Gauges.drawTime(bar, fraction: r.percent.map { $0 / 100 }, vertical: false)
                }
                NSGraphicsContext.restoreGraphicsState()
                y += 12 + 4
                ((r.subtitle ?? "") as NSString).draw(at: NSPoint(x: pad, y: y),
                                                      withAttributes: [.font: textFont, .foregroundColor: NSColor.secondaryLabelColor])
                y += 15 + 8
            case .separator:
                NSColor.separatorColor.setFill()
                NSRect(x: pad, y: y + 4, width: inner, height: 1).fill()
                y += 9
            case .text, .errorText:
                let color: NSColor = r.kind == .errorText ? .systemRed : .secondaryLabelColor
                let h = textHeight(r.title)
                (r.title as NSString).draw(with: NSRect(x: pad, y: y, width: inner, height: h), options: [.usesLineFragmentOrigin],
                                           attributes: [.font: textFont, .foregroundColor: color])
                y += h + 4
            }
        }
    }
}
