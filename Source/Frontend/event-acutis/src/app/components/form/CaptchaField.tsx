import type { ReactNode } from 'react'
import { Button } from '@app/components/ui'

export interface CaptchaFieldProps {
  /** Id of the block (`captchaSignUp`); the image and the button take `{id}Image` and `{id}Refresh`. */
  id: string
  /** The captcha image as a data address, from the API; empty while it loads. */
  image?: string
  /** True while a new image is being fetched: the refresh button shows its loader. */
  loading?: boolean
  /** Called when the visitor asks for another image. */
  onRefresh: () => void
  /** The input the visitor types the characters in (a bound `FormTextField`), so the form keeps the value and its error. */
  children: ReactNode
}

/**
 * The built-in captcha of a public form: the image made by the API, a Refresh Image button and the answer input the page passes in. The server makes the image and decides whether the
 * answer is right (once per image); this block only shows it. The image holds no readable text for a screen reader, so the answer input says what to do.
 */
export function CaptchaField({ id, image, loading, onRefresh, children }: CaptchaFieldProps) {
  return (
    <div id={id} className="flex flex-col gap-2">
      <div className="flex flex-wrap items-center gap-3">
        <div className="flex h-[72px] w-[224px] items-center justify-center overflow-hidden rounded-lg border border-field-border bg-field">
          {image ? <img id={`${id}Image`} src={image} alt="Captcha image: type the characters you see" width={224} height={72} /> : null}
        </div>
        <Button id={`${id}Refresh`} variant="outline" size="sm" loading={loading} onClick={onRefresh}>Refresh Image</Button>
      </div>
      {children}
    </div>
  )
}
