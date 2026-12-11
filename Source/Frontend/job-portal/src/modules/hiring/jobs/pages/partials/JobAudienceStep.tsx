import { useMemo, type ReactNode } from 'react'
import { useFormState, useWatch, type Control, type UseFormSetValue } from 'react-hook-form'
import { CheckboxGroup, FormCheckbox, FormRadioGroup, FormSection, FormSwitch, toDropdownOptions } from '@app/components/formControls'
import { Show, Text } from '@app/components/layout'
import { Alert } from '@app/components/ui'
import type { JobAudience, JobDetail, JobFormValues } from '../../types/Job.types'
import { arrayErrorMessage, audienceGroupKey, groupTickChoices, groupTickOptions, showsGroups, withGroupTicks } from '../../utils/jobUtils'
import { AUDIENCE_HINTS, AUDIENCE_SCOPE, AUDIENCE_SCOPE_OPTIONS } from '../../validators/Job.validator'
import { JobAudienceGroupPicker } from './JobAudienceGroupPicker'
import { JobAudienceOwnPlaces } from './JobAudienceOwnPlaces'
import { JobAudiencePicker } from './JobAudiencePicker'

export interface JobAudienceStepProps {
  /** The step bar (Back, Next, Save, Publish, Cancel), drawn as the footer of this step's panel. */
  footer?: ReactNode
  control: Control<JobFormValues>
  setValue: UseFormSetValue<JobFormValues>
  /** The saved job; `undefined` on the add page before the first save (the audience needs the job id). */
  job: JobDetail | undefined
  /** The saved audience (`GetJobAudience`); `undefined` before the first save. */
  audience: JobAudience | undefined
  pageTitle: string
  /** The form is being saved: the controls wait. */
  busy: boolean
}

/**
 * Step 7, Who Can See It, in two sections. **Where**: Everyone (every person in the ecosystem) or chosen places. A Parish Poster ticks the own parish, deanery or
 * diocese; a Diocese or Organization Poster searches dioceses, deaneries and parishes and adds them. Also Open To People Who Want To Work Here sets the
 * open-to-movers flag. With Everyone the chosen places stay (switching back keeps them) but only the Everyone row is sent: the two are never combined.
 * **Who** (JP8 D8-16): Limit To Groups; the role kinds (`hasChoices` false) as ticks and, for each kind with choices, a server-searched picker; the kinds come from
 * `GetJobAudience`'s `groupKinds`, never from a constant, and the section is hidden when the API offers none and the job holds none. Turning the switch off keeps
 * the picks but sends no group. Saved after the job (`SaveJobAudience`) when it changed; before the first save the step only says so.
 */
export function JobAudienceStep({ footer, control, setValue, job, audience, pageTitle, busy }: JobAudienceStepProps) {
  //#region Hooks
  const scope = useWatch({ control, name: 'audienceScope' })
  const limitGroups = useWatch({ control, name: 'audienceLimitGroups' })
  const groups = useWatch({ control, name: 'audienceGroups' })
  const { errors } = useFormState({ control, name: 'audienceGroups' })
  //#endregion

  //#region Functions
  const kinds = useMemo(() => audience?.groupKinds ?? [], [audience])
  const pickedKinds = useMemo(() => kinds.filter((kind) => kind.hasChoices), [kinds])
  const tickChoices = useMemo(() => groupTickChoices(kinds, groups), [kinds, groups])
  const tickOptions = useMemo(() => toDropdownOptions(groupTickOptions(tickChoices)), [tickChoices])
  const ticked = useMemo(() => groups.map(audienceGroupKey), [groups])
  //#endregion

  //#region Handlers
  const tick = (keys: string[]) => {
    setValue('audienceGroups', withGroupTicks(groups, tickChoices, keys), { shouldDirty: true, shouldValidate: true })
  }
  //#endregion

  //#region Render
  if (!job || !audience) {
    return (
      <FormSection footer={footer} id="sectionJobAudience" title="Who Can See It">
        <Alert tone="info" title="Who Can See It">Save the draft first: who can see the job can be chosen once the job is saved.</Alert>
      </FormSection>
    )
  }

  return (
    <FormSection footer={footer} id="sectionJobAudience" title="Who Can See It" description="Everyone means every person in the Catholic Connect ecosystem. A change to a scheduled or open job is logged.">
      <FormSection id="sectionJobAudienceWhere" title="Where" level="secondary">
        <FormRadioGroup control={control} id="rdoJobAudienceScope" name="audienceScope" legend="Who Can See It" required inline options={AUDIENCE_SCOPE_OPTIONS} disabled={busy} />
        <Show when={scope === AUDIENCE_SCOPE.places}>
          <Show when={audience.anyPlace} fallback={<JobAudienceOwnPlaces control={control} setValue={setValue} pageTitle={pageTitle} busy={busy} />}>
            <JobAudiencePicker control={control} setValue={setValue} pageTitle={pageTitle} busy={busy} />
          </Show>
        </Show>
        <FormCheckbox control={control} id="chkJobOpenToMovers" name="openToMovers" label="Also Open To People Who Want To Work Here" hint={AUDIENCE_HINTS.openToMovers} disabled={busy} />
      </FormSection>
      <Show when={showsGroups(audience)}>
        <FormSection id="sectionJobAudienceWho" title="Who" description={AUDIENCE_HINTS.groups} level="secondary">
          <FormSwitch control={control} id="chkJobAudienceLimitGroups" name="audienceLimitGroups" label="Limit To Groups" disabled={busy} />
          <Show when={limitGroups}>
            <Show when={tickOptions.length > 0}>
              <CheckboxGroup name="chkJobAudienceGroupTicks" label="Groups" options={tickOptions} value={ticked} onValueChange={tick} disabled={busy} direction="vertical" />
            </Show>
            {pickedKinds.map((kind) => (
              <JobAudienceGroupPicker key={kind.groupKind} control={control} setValue={setValue} kind={kind} anyPlace={audience.anyPlace} pageTitle={pageTitle} busy={busy} />
            ))}
            <Show when={arrayErrorMessage(errors.audienceGroups)}>
              <Text id="txtJobAudienceGroupsError" tone="danger">{arrayErrorMessage(errors.audienceGroups)}</Text>
            </Show>
          </Show>
        </FormSection>
      </Show>
    </FormSection>
  )
  //#endregion
}
