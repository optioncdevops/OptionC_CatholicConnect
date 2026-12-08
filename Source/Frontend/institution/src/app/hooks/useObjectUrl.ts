import { useEffect, useState } from 'react'

/**
 * An object URL for a file or blob (a photo preview, or the photo the API sent), revoked when the file changes or the page closes. The
 * state is set in the effect, so React's strict mode (effect, cleanup, effect again) never leaves a revoked URL on screen.
 */
export function useObjectUrl(source: Blob | null | undefined): string | undefined {
  const [url, setUrl] = useState<string>()
  useEffect(() => {
    if (!source) {
      setUrl(undefined)
      return undefined
    }
    const next = URL.createObjectURL(source)
    setUrl(next)
    return () => { URL.revokeObjectURL(next) }
  }, [source])
  return url
}
