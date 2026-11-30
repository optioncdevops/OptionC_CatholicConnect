import { Check, CircleDashed, ListChecks } from '@app/components/icons/fontAwesome'
import { Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, MenuDropdown, ProgressBar, type MenuItemDef } from '@app/components/ui'
import type { DioceseFormValues } from '../../types/Diocese.types'

/** The details that make a diocese profile complete: the form key, the label, and the id of the control that holds it. */
const CHECKS: readonly { key: keyof DioceseFormValues; label: string; controlId: string }[] = [
  { key: 'name', label: 'Diocese Name', controlId: 'txtName' },
  { key: 'motto', label: 'Motto', controlId: 'txtMotto' },
  { key: 'bishopId', label: 'Bishop', controlId: 'ddlBishop' },
  { key: 'startedOn', label: 'Start Date', controlId: 'dtpStartDate' },
  { key: 'establishedOn', label: 'Establishment Date', controlId: 'dtpEstablishmentDate' },
  { key: 'addressLine1', label: 'Address', controlId: 'txtAddressLine1' },
  { key: 'email', label: 'Email', controlId: 'txtEmail' },
  { key: 'mobile', label: 'Mobile Number', controlId: 'txtMobileNumber' },
  { key: 'website', label: 'Website', controlId: 'txtWebsite' },
  { key: 'history', label: 'History', controlId: 'txtaHistory' },
]

/** A rich-text value is empty when it holds no text once its tags are removed. */
const hasText = (value: string | undefined): boolean => (value ?? '').replace(/<[^>]*>/g, '').trim().length > 0

/** Moves the person to a control: scrolls it into view and focuses it (no animation when reduced motion is asked for). */
const goTo = (controlId: string) => {
  const target = document.getElementById(controlId)
  if (!target) return
  const calm = window.matchMedia('(prefers-reduced-motion: reduce)').matches
  target.scrollIntoView({ behavior: calm ? 'auto' : 'smooth', block: 'center' })
  target.focus({ preventScroll: true })
}

export interface ProfileCompletenessProps {
  /** What the form holds now. */
  values: Partial<DioceseFormValues>
}

/**
 * How complete the diocese profile is, from what the form holds now (the calculation is unchanged), as one small button at the end of the title row:
 * "Profile 30% Complete". It opens a menu with a progress bar and the details still empty, each one a jump to its field. A complete profile is a green badge.
 */
export function ProfileCompleteness({ values }: ProfileCompletenessProps) {
  //#region Render
  const missing = CHECKS.filter((check) => !hasText(values[check.key]))
  const done = CHECKS.length - missing.length
  const percent = Math.round((done / CHECKS.length) * 100)
  if (missing.length === 0) return <Badge tone="success"><Icon as={Check} size="xs" />Profile Complete</Badge>
  const items: MenuItemDef[] = missing.map((check) => ({ key: check.key, id: `menuItemFill${check.controlId}`, label: check.label, icon: <Icon as={CircleDashed} size="sm" />, onSelect: () => { goTo(check.controlId) } }))
  const header = (
    <Stack gap={1}>
      <Text weight="semibold">Add These To Complete Your Profile</Text>
      <ProgressBar label="Profile Completeness" value={done} max={CHECKS.length} tone="success" showValue />
    </Stack>
  )
  return (
    <MenuDropdown id="menuProfileCompleteness" items={items} header={header} render={(trigger) => <Button id="btnProfileCompleteness" variant="outline" startIcon={<Icon as={ListChecks} />} {...trigger}>{`Profile ${String(percent)}% Complete`}</Button>} />
  )
  //#endregion
}
