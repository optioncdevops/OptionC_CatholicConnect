export interface FileFrameProps {
  /** Id of the frame (`frmDocument`). */
  id?: string
  /** The address of the file (a PDF or a picture); the browser's own viewer shows it, with its zoom, print and download. */
  src: string
  /** What the frame shows, read by screen readers (the file name). */
  title: string
}

/** One file on the whole page, shown by the browser's own viewer: the page of a document opened in a new tab. */
export function FileFrame({ id, src, title }: FileFrameProps) {
  return <iframe id={id} src={src} title={title} className="block h-dvh w-full border-0 bg-surface" />
}
