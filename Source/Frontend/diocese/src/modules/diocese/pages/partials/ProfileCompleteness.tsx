import { CircleDashed } from 'lucide-react'
import { Row, Stack, Text } from '@app/components/layout'
import { Button, Icon, ProgressRing } from '@app/components/ui'
import type { DioceseFormValues } from '../../types/Diocese.types'

/** The details that make a diocese profile complete: the form key, the label, and the id of the control that holds it. */
const CHECKS: readonly { key: keyof DioceseFormValues; label: string; controlId: string }[] = [
  { key: 'name', label: 'Diocese Name', controlId: 'txtName' },
  { key: 'motto', label: 'Motto', controlId: 'txtMotto' },
  { key: 'bishopId', label: 'Bishop', controlId: 'ddlBishop' },
  { key: 'startedOn', label: 'Start Date', controlId: 'dtpStartDate' },
  { key: 'establishedOn', label: 'Establishment Date', controlId: 'dtpEstablishmentDate' },
  { key: 'addressLine1', label: 'Address', controlId: 'txtaAddressLine1' },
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

/** How complete the diocese profile is, from what the form holds now: a ring and a jump button to the next details still missing. Sits in the identity card. */
export function ProfileCompleteness({ values }: ProfileCompletenessProps) {
  //#region Render
  const missing = CHECKS.filter((check) => !hasText(values[check.key]))
  const next = missing.slice(0, 2)
  const percent = Math.round(((CHECKS.length - missing.length) / CHECKS.length) * 100)
  return (
    <Row id="cardProfileCompleteness" gap={3}>
      <ProgressRing value={CHECKS.length - missing.length} max={CHECKS.length} size={52} label={`${String(percent)}%`} name="Profile Completeness" />
      <Stack gap={0}>
        <Text weight="semibold">{missing.length === 0 ? 'Profile Complete' : 'Profile Completeness'}</Text>
        {missing.length === 0 ? (
          <Text tone="muted">Every key detail is filled in.</Text>
        ) : (
          <Row gap={1}>
            <Text tone="muted">Add:</Text>
            {next.map((check) => (
              <Button key={check.key} id={`btnFill${check.controlId}`} variant="ghost" size="xs" startIcon={<Icon as={CircleDashed} size="xs" />} onClick={() => { goTo(check.controlId) }}>{check.label}</Button>
            ))}
            {missing.length > next.length && <Text tone="muted">{`+${String(missing.length - next.length)}`}</Text>}
          </Row>
        )}
      </Stack>
    </Row>
  )
  //#endregion
}
