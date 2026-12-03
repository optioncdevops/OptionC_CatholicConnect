import type { ReactNode } from 'react'
import { Button, type ButtonProps } from '@app/components/ui/Button'
import { IconButton, type IconButtonProps } from '@app/components/ui/IconButton'
import { AppIcon, type AppIconName } from '@app/components/icons'

/** The look a named button takes: `cancel` is the quiet outline, `delete` the red one. */
export const BUTTON_PRESETS = {
  cancel: { variant: 'outline' },
  delete: { variant: 'danger' },
} as const satisfies Record<string, Pick<ButtonProps, 'variant'>>

export interface CommonButtonProps extends ButtonProps {
  /** Icon before the text, as `startIcon`. */
  iconLeft?: ReactNode
}

/** The button of the form controls' dialogs: the shared `Button` with the `iconLeft` name they use. */
export function CommonButton({ iconLeft, startIcon, ...rest }: CommonButtonProps) {
  return <Button {...rest} startIcon={iconLeft ?? startIcon} />
}

export interface CommonIconButtonProps extends Omit<IconButtonProps, 'icon' | 'label'> {
  /** The icon, by name. */
  iconName: AppIconName
  /** The accessible name (the `aria-label` of the call). */
  'aria-label': string
}

/** An icon-only button of the form controls' dialogs: the shared `IconButton` with the icon given by name. */
export function CommonIconButton({ iconName, 'aria-label': label, ...rest }: CommonIconButtonProps) {
  return <IconButton {...rest} label={label} icon={<AppIcon name={iconName} size="sm" />} />
}
