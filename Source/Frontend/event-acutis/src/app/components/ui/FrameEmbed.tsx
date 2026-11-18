export interface FrameEmbedProps {
  /** Id of the frame (`frmPayment`). */
  id?: string
  /** The address shown in the frame. */
  src: string
  /** Accessible name of the frame: what it shows. */
  title: string
}

/**
 * A page of another address shown inside the current page (for example the page of a payment provider), the full width of its container. The frame is sandboxed: the page may run
 * scripts, send forms and open windows, and keeps its own origin, but it cannot navigate the portal or use anything else of it; no referrer is sent to it.
 */
export function FrameEmbed({ id, src, title }: FrameEmbedProps) {
  return <iframe id={id} src={src} title={title} sandbox="allow-scripts allow-forms allow-same-origin allow-popups" referrerPolicy="no-referrer" className="h-[32rem] w-full rounded-lg border border-line bg-surface" />
}
