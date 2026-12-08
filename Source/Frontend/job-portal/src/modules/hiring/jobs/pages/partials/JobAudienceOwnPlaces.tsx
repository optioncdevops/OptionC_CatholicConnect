import { useMemo } from 'react'
import { useFormState, useWatch, type Control, type UseFormSetValue } from 'react-hook-form'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { CheckboxGroup, FormSection, toDropdownOptions } from '@app/components/formControls'
import { Show } from '@app/components/layout'
import { Alert, Skeleton } from '@app/components/ui'
import { useAudiencePlaces } from '../../hooks/useJobs'
import type { JobFormValues } from '../../types/Job.types'
import { arrayErrorMessage, audiencePlaceKey, ownPlaceChoices, ownPlaceOptions, toAudiencePlaceQuery } from '../../utils/jobUtils'
import { AUDIENCE_HINTS, AUDIENCE_KIND } from '../../validators/Job.validator'

export interface JobAudienceOwnPlacesProps {
  control: Control<JobFormValues>
  setValue: UseFormSetValue<JobFormValues>
  pageTitle: string
  /** The form is being saved: the ticks wait. */
  busy: boolean
}

/**
 * The chosen places of a Parish Poster: ticks for the own parish, its deanery and its diocese, read from `GetAudiencePlaces` (the server returns only the own
 * place of each kind). A chosen place that is not among them stays ticked so it can be removed.
 */
export function JobAudienceOwnPlaces({ control, setValue, pageTitle, busy }: JobAudienceOwnPlacesProps) {
  //#region Hooks
  const parish = useAudiencePlaces(toAudiencePlaceQuery(AUDIENCE_KIND.parish, ''), true)
  const deanery = useAudiencePlaces(toAudiencePlaceQuery(AUDIENCE_KIND.deanery, ''), true)
  const diocese = useAudiencePlaces(toAudiencePlaceQuery(AUDIENCE_KIND.diocese, ''), true)
  const places = useWatch({ control, name: 'audiencePlaces' })
  const { errors } = useFormState({ control, name: 'audiencePlaces' })
  //#endregion

  //#region Functions
  const loading = parish.isLoading || deanery.isLoading || diocese.isLoading
  const error = parish.error ?? deanery.error ?? diocese.error
  const choices = useMemo(
    () => ownPlaceChoices([...(parish.data?.items ?? []), ...(deanery.data?.items ?? []), ...(diocese.data?.items ?? [])], places),
    [parish.data, deanery.data, diocese.data, places],
  )
  const options = useMemo(() => toDropdownOptions(ownPlaceOptions(choices)), [choices])
  const ticked = useMemo(() => places.map(audiencePlaceKey), [places])
  //#endregion

  //#region Handlers
  const tick = (keys: string[]) => {
    setValue('audiencePlaces', choices.filter((place) => keys.includes(audiencePlaceKey(place))), { shouldDirty: true, shouldValidate: true })
  }
  //#endregion

  //#region Render
  return (
    <FormSection id="sectionJobAudienceOwnPlaces" title="Chosen Places" description={AUDIENCE_HINTS.ownPlaces} level="tertiary">
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={!loading} fallback={<Skeleton height="lg" />}>
        <CheckboxGroup name="chkJobAudienceOwnPlaces" label="Places" options={options} value={ticked} onValueChange={tick} disabled={busy} direction="vertical"
          error={arrayErrorMessage(errors.audiencePlaces)} />
      </Show>
    </FormSection>
  )
  //#endregion
}
