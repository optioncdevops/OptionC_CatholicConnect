import { useMemo, useState } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, type FieldErrors } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormCheckbox, FormGrid, FormRadioGroup, FormRequiredNote, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Stack } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useCreatePrayerRequest, usePrayerWallSummary } from '../../hooks/usePrayerWall'
import type { PrayerRequestFormValues } from '../../types/PrayerWall.types'
import { CATEGORY_OPTIONS, audienceOptions, emptyPrayerRequest, toPrayerRequestInput } from '../../utils/prayerWallUtils'
import { PRAYER_FIELD_LIMITS, prayerRequestSchema } from '../../validators/PrayerWall.validator'

interface PrayerRequestFormProps {
  pageTitle: string
  autoFocus?: boolean
  /** Show the Cancel button; the inline form of the Prayer Wall tab has only Submit. */
  showCancel?: boolean
  onSuccess?: () => void
  onCancel?: () => void
}

/**
 * Request a Prayer form: groups request details together, shows Parish Prayer Wall, Prayer Chain Only, and Clergy Only
 * as distinct audience choices with visibility descriptions, and places anonymity and Prayers of the Faithful above Submit.
 */
export function PrayerRequestForm({ pageTitle, autoFocus = false, showCancel = true, onSuccess, onCancel }: PrayerRequestFormProps) {
  //#region Hooks
  const create = useCreatePrayerRequest()
  const summary = usePrayerWallSummary()
  const moderation = useFeatureAccess('/prayer-requests')
  //#endregion

  //#region States
  const [formError, setFormError] = useState<string>()
  //#endregion

  //#region Form
  const { control, handleSubmit, reset, formState: { isSubmitting, isDirty } } = useForm<PrayerRequestFormValues>({
    resolver: zodResolver(prayerRequestSchema),
    defaultValues: emptyPrayerRequest(),
  })
  const audiences = useMemo(() => audienceOptions(summary.data?.chainMemberCount ?? 0, !moderation.canWrite), [summary.data?.chainMemberCount, moderation.canWrite])
  //#endregion

  //#region Handlers
  const handleValid = async (v: PrayerRequestFormValues) => {
    setFormError(undefined)
    try {
      notify.result(pageTitle, await create.mutateAsync(toPrayerRequestInput(v)))
      reset(emptyPrayerRequest())
      onSuccess?.()
    } catch (e) {
      setFormError(errorMessage(e))
    }
  }

  const handleInvalid = (errors: FieldErrors<PrayerRequestFormValues>) => {
    notify.error(pageTitle, collectFieldErrorMessages(errors))
  }
  //#endregion

  //#region Render
  return (
    <Form id="formPrayerRequest" onSubmit={(e) => { void handleSubmit(handleValid, handleInvalid)(e) }} error={formError} errorTitle={pageTitle} dirty={isDirty} submitting={isSubmitting}>
      <FormRequiredNote id="txtPrayerRequiredNote" placement="inline" />
      <Stack gap={4}>
        <FormGrid cols={2}>
          <FormTextField control={control} id="txtPrayFor" name="prayFor" label="Pray For" required autoFocus={autoFocus} placeholder="Enter pray for, e.g. my father, Robert" maxLength={PRAYER_FIELD_LIMITS.prayFor} autoComplete="off" />
          <FormSelect control={control} id="ddlPrayerCategory" name="category" label="Category" required placeholder="Select category" clearable={false} options={CATEGORY_OPTIONS} />
          <FormSpan span="full">
            <FormTextField control={control} id="txtPostedAs" name="postedAs" label="Posted As" placeholder="Optional, e.g. Tom & Jenny" maxLength={PRAYER_FIELD_LIMITS.postedAs} autoComplete="off" />
          </FormSpan>
          <FormSpan span="full">
            <FormTextarea control={control} id="txtaPrayerIntention" name="intention" label="Your Intention" rows={4} placeholder="Share as much or as little as you like." maxLength={PRAYER_FIELD_LIMITS.intention} showCount />
          </FormSpan>
        </FormGrid>
        <FormRadioGroup control={control} id="rdoPrayerAudience" name="audience" legend="Share With" required options={audiences} />
        <Stack gap={2}>
          <FormCheckbox control={control} id="chkPrayerAnonymous" name="isAnonymous" label="Post Anonymously" />
          <FormCheckbox control={control} id="chkPrayerFaithful" name="includeInPrayersOfFaithful" label="Include In The Prayers Of The Faithful On Sunday" />
        </Stack>
      </Stack>
      <FormActions>
        <Button startIcon={<Icon as={Save} />} id="btnSubmitPrayerRequest" type="submit" variant="primary" loading={isSubmitting}>Submit Prayer Request</Button>
        {showCancel ? (
          <Button
            startIcon={<Icon as={X} />}
            id="btnCancelPrayerRequest"
            variant="outline"
            disabled={isSubmitting}
            onClick={() => {
              reset(emptyPrayerRequest())
              setFormError(undefined)
              onCancel?.()
            }}
          >
            Cancel
          </Button>
        ) : null}
      </FormActions>
    </Form>
  )
  //#endregion
}
