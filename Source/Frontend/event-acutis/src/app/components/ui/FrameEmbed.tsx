export interface FrameEmbedProps {
  /** Id of the frame (`frmPayment`). */
  id?: string
  /** The address shown in the frame. */
  src: string
  /** Accessible name of the frame: what it shows. */
  title: string
}

/** A page of another address shown inside the current page (for example the page of a payment provider), the full width of its container. */
export function FrameEmbed({ id, src, title }: FrameEmbedProps) {
  return <iframe id={id} src={src} title={title} className="h-[32rem] w-full rounded-lg border border-line bg-surface" />
}
