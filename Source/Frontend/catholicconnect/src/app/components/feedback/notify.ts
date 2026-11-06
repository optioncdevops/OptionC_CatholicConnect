import { toast } from 'sonner'

/** The one way to show a toast, so every message looks and times the same. */
export const notify = {
  success: (message: string) => toast.success(message),
  error: (message: string) => toast.error(message, { duration: 8000 }),
  info: (message: string) => toast.info(message),
  warning: (message: string) => toast.warning(message),
}
