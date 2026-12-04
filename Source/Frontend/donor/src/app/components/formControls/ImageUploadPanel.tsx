import type { ReactNode } from 'react'

export interface ImageUploadPanelProps {
  /** The image shown on the left (an `ImagePreview`), held at most 14rem wide in its framed, tinted area. */
  preview: ReactNode
  /** The upload control on the right (a `FileDropzone`); left out when the user may only look. */
  children?: ReactNode
}

/**
 * An image beside its upload: the preview centred in a framed, tinted area on the left and the upload control centred on the right, one under the
 * other on a phone (Donor Create Survey, 2026-12-03).
 */
export function ImageUploadPanel({ preview, children }: ImageUploadPanelProps) {
  return (
    <div className="grid grid-cols-1 items-center gap-5 md:grid-cols-2">
      <div className="flex min-h-72 items-center justify-center rounded-xl border border-line bg-surface-muted/60 p-3">
        <div className="w-full max-w-[14rem]">{preview}</div>
      </div>
      <div className="flex min-h-80 items-center px-1 sm:px-6">
        <div className="flex w-full flex-col gap-3">{children}</div>
      </div>
    </div>
  )
}
