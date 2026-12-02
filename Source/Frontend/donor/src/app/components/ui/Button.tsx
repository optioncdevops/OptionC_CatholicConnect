import type { ButtonHTMLAttributes, ReactNode, Ref } from 'react'
import { Loader2 } from '@app/components/icons/fontAwesome'
import { cn } from '@app/utilities/cn'

export type ButtonVariant = 'primary' | 'secondary' | 'outline' | 'ghost' | 'danger' | 'success' | 'warning' | 'info'
export type ButtonSize = 'xs' | 'sm' | 'md' | 'lg'

/**
 * Flat fills (Unified Directory look): a solid colour with a one-step darker hover and press, no lift, the same in light and dark (a hover never gets lighter,
 * so the white text keeps its 4.5:1: primary 8.4, danger 4.8, success 5.5, warning 5.0, info 5.2 on the resting fill and more on the hover).
 */
const VARIANT: Record<ButtonVariant, string> = {
  primary: 'bg-primary-600 text-white shadow-card hover:bg-primary-700 active:bg-primary-800',
  secondary: 'bg-primary-50 text-primary-700 hover:bg-primary-100 active:bg-primary-200 dark:bg-primary-950 dark:text-primary-200 dark:hover:bg-primary-900',
  outline: 'border-primary-300 bg-transparent text-primary-800 shadow-card hover:bg-primary-50 active:bg-primary-100 dark:border-primary-600 dark:text-primary-100 dark:hover:bg-primary-900/40 dark:active:bg-primary-900/60',
  ghost: 'text-fg hover:bg-surface-muted active:bg-line',
  danger: 'bg-danger-600 text-white shadow-card hover:bg-danger-700 active:bg-danger-800',
  success: 'bg-success-700 text-white shadow-card hover:bg-success-800 active:bg-success-800',
  warning: 'bg-warning-700 text-white shadow-card hover:bg-warning-800 active:bg-warning-800',
  info: 'bg-info-600 text-white shadow-card hover:bg-info-700 active:bg-info-800',
}

/** Fixed heights (28, 32, 36 and 44 px) so a button, a field and a table toolbar line up. */
const SIZE: Record<ButtonSize, string> = {
  xs: 'h-7 gap-1.5 px-3 text-xs',
  sm: 'h-8 gap-1.5 px-3.5 text-xs',
  md: 'h-9 gap-2 px-4 text-sm',
  lg: 'h-11 gap-2 px-5 text-sm md:text-base',
}

/** Icon size that goes with the button size. */
const ICON_SIZE: Record<ButtonSize, string> = {
  xs: 'size-3.5',
  sm: 'size-4',
  md: 'size-4',
  lg: 'size-5',
}

export const buttonClass = (variant: ButtonVariant = 'primary', size: ButtonSize = 'md', className?: string) =>
  cn(
    'relative inline-flex shrink-0 items-center justify-center rounded-lg border border-transparent font-medium whitespace-nowrap transition-colors duration-150 focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-ring/80 focus-visible:ring-offset-2 focus-visible:ring-offset-page disabled:pointer-events-none disabled:opacity-50',
    VARIANT[variant],
    SIZE[size],
    className,
  )

export interface ButtonProps extends ButtonHTMLAttributes<HTMLButtonElement> {
  variant?: ButtonVariant
  size?: ButtonSize
  loading?: boolean
  startIcon?: ReactNode
  endIcon?: ReactNode
  fullWidth?: boolean
  ref?: Ref<HTMLButtonElement>
}

/** The one button. `loading` disables it and shows a spinner; `type` defaults to `button` so it never submits a form by accident. */
export function Button({ variant, size = 'md', loading, startIcon, endIcon, fullWidth, className, children, disabled, type = 'button', ref, ...rest }: ButtonProps) {
  return (
    <button ref={ref} type={type} data-variant={variant ?? 'primary'} disabled={disabled || loading} aria-busy={loading || undefined} className={buttonClass(variant, size, cn(fullWidth && 'w-full', children == null && 'aspect-square px-0', className))} {...rest}>
      {loading ? <Loader2 className={cn(ICON_SIZE[size], 'animate-spin')} aria-hidden /> : startIcon}
      {children}
      {!loading && endIcon}
    </button>
  )
}
