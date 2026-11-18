import { useEffect, useState } from 'react'
import QRCode from 'qrcode'

export interface QrCodeProps {
  /** Id of the picture (`imgTicketQr1`). */
  id?: string
  /** The text the code holds. */
  value: string
  /** Width and height in pixels. */
  size?: number
  /** Accessible name: what the code stands for. */
  label: string
}

/** A QR code drawn in the browser from `value` (a ticket code, as the legacy ticket carried one); nothing is sent anywhere and nothing is shown while it is drawn. */
export function QrCode({ id, value, size = 144, label }: QrCodeProps) {
  const [source, setSource] = useState('')

  useEffect(() => {
    let current = true
    QRCode.toDataURL(value, { margin: 1, width: size, errorCorrectionLevel: 'M' })
      .then((url) => { if (current) setSource(url) })
      .catch(() => { if (current) setSource('') })
    return () => { current = false }
  }, [value, size])

  if (source === '') return <div id={id} role="img" aria-label={label} style={{ width: size, height: size }} />
  return <img id={id} src={source} alt={label} width={size} height={size} />
}
