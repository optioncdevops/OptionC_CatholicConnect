import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Briefcase, MapPin, Plus, Save, UserRound, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextField, FormTextarea } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Button, Icon, Modal, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { toPositiveInt } from '@app/utilities/valueConvert'
import { useAddSite, usePlacementLookups, useSavePlacement } from '../../hooks/useInternships'
import type { NewSiteValues, PlacementDetail, PlacementFormValues } from '../../types/Internships.types'
import { CHANNEL_OPTIONS, SITE_TYPE_OPTIONS, TERM_OPTIONS, channelOfSite, siteOptions, toNewSiteInput, toPlacementFormValues, toPlacementInput } from '../../utils/internshipsUtils'
import { INTERNSHIP_FIELD_LIMITS, newSiteSchema, placementSchema } from '../../validators/Internships.validator'

const TITLE = 'Internships'

export interface PlacementFormModalProps {
  open: boolean
  /** The placement to edit (Proposed only), or null for a new one. */
  placement: PlacementDetail | null
  onClose: () => void
  /** A new placement was saved (its id). */
  onSaved?: (id: number) => void
}

/**
 * New Placement / Edit Placement (a drawer): the seminarian, the site (from Settings, or a new site added inline), the supervisor (filled in from the site),
 * the channel the supervisor uses, the term and dates, the hour targets and the goals. Saving sends a new placement to the sponsor for site approval.
 */
export function PlacementFormModal({ open, placement, onClose, onSaved }: PlacementFormModalProps) {
  //#region Hooks
  const { data: lookups } = usePlacementLookups()
  const save = useSavePlacement()
  const addSite = useAddSite()
  //#endregion

  //#region States
  const [error, setError] = useState<string>()
  const [addingSite, setAddingSite] = useState(false)
  //#endregion

  //#region Form
  const title = placement ? 'Edit Placement' : 'New Placement'
  const { control, handleSubmit, reset, setValue } = useForm<PlacementFormValues>({ resolver: zodResolver(placementSchema), mode: 'onBlur', defaultValues: toPlacementFormValues(placement) })
  const siteForm = useForm<NewSiteValues>({ resolver: zodResolver(newSiteSchema), mode: 'onBlur', defaultValues: { name: '', type: '', address: '' } })
  const { reset: resetSite } = siteForm
  const siteId = useWatch({ control, name: 'siteId' })
  const sites = useMemo(() => lookups?.sites ?? [], [lookups])
  //#endregion

  //#region Effects
  useEffect(() => {
    if (open) {
      reset(toPlacementFormValues(placement))
      resetSite({ name: '', type: '', address: '' })
      setAddingSite(false)
      setError(undefined)
    }
  }, [open, placement, reset, resetSite])

  // Choosing another site fills in its supervisor and the channel it suggests (the placement's own supervisor stays while its site is unchanged).
  useEffect(() => {
    const site = sites.find((item) => String(item.id) === siteId)
    if (!site || (placement && String(placement.siteId) === siteId)) return
    setValue('supervisorName', site.supervisorName, { shouldValidate: site.supervisorName !== '' })
    setValue('supervisorEmail', site.supervisorEmail)
    setValue('supervisorPhone', site.supervisorPhone)
    setValue('channel', channelOfSite(site), { shouldValidate: true })
  }, [siteId, sites, placement, setValue])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    setError(undefined)
    save.mutate({ id: placement?.id ?? null, input: toPlacementInput(values, toPositiveInt) }, {
      onSuccess: (result) => { notify.result(TITLE, result); onClose(); if (!placement) onSaved?.(result.data) },
      onError: (e) => { setError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(title, collectFieldErrorMessages(errors)) })

  const submitSite = siteForm.handleSubmit((values) => {
    addSite.mutate(toNewSiteInput(values), {
      onSuccess: (result) => {
        notify.result('Add New Site', result)
        setValue('siteId', String(result.data), { shouldValidate: true })
        setAddingSite(false)
        resetSite({ name: '', type: '', address: '' })
      },
      onError: (e) => { notify.failure('Add New Site', e) },
    })
  }, (errors) => { notify.error('Add New Site', collectFieldErrorMessages(errors)) })
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgPlacement"
      open={open}
      onClose={onClose}
      title={title}
      description={placement ? placement.seminarian : 'Saving sends the placement to the sponsor for site approval.'}
      placement="right"
      size="lg"
      footer={(
        <>
          <Button id="btnSavePlacement" type="submit" form="formPlacement" startIcon={<Icon as={Save} />} loading={save.isPending}>Save</Button>
          <Button id="btnCancelPlacement" variant="outline" startIcon={<Icon as={X} />} onClick={onClose}>Cancel</Button>
        </>
      )}
    >
      <Stack gap={4}>
        <Form id="formPlacement" onSubmit={(e) => { void submit(e) }} error={error} errorTitle={title}>
          <FormRequiredNote id="txtPlacementRequiredNote" placement="inline" />
          <FormSection id="sectionPlacementSite" title="Seminarian And Site" icon={<Icon as={MapPin} />} level="secondary">
            <FormGrid cols={2}>
              <FormSelect control={control} id="ddlPlacementSeminarian" name="seminarianId" label="Seminarian" placeholder="Select seminarian" options={lookups?.seminarians ?? []} disabled={Boolean(placement)} required />
              <FormSelect control={control} id="ddlPlacementSite" name="siteId" label="Site" placeholder="Select site" options={siteOptions(sites)} required />
              <FormSpan>
                <Row>
                  <Button id="btnShowAddSite" variant="ghost" size="xs" startIcon={<Icon as={Plus} />} onClick={() => { setAddingSite((value) => !value) }}>Add New Site</Button>
                </Row>
              </FormSpan>
            </FormGrid>
          </FormSection>
          <FormSection id="sectionPlacementSupervisor" title="Supervisor" icon={<Icon as={UserRound} />} level="secondary" description="Filled in from the site; it can be changed.">
            <FormGrid cols={2}>
              <FormTextField control={control} id="txtSupervisorName" name="supervisorName" label="Supervisor Name" placeholder="Enter supervisor name" maxLength={INTERNSHIP_FIELD_LIMITS.name} required />
              <FormSelect control={control} id="ddlSupervisorChannel" name="channel" label="Supervisor Channel" placeholder="Select supervisor channel" options={CHANNEL_OPTIONS} searchable={false} hint="Parish Portal: the supervisor works in the Parish Portal. Emailed Link: a secure link by e-mail. External Upload: the Admin attaches the evaluation." required />
              <FormTextField control={control} id="txtSupervisorEmail" name="supervisorEmail" label="Supervisor Email" type="email" placeholder="Enter supervisor email" maxLength={INTERNSHIP_FIELD_LIMITS.email} />
              <FormTextField control={control} id="txtSupervisorPhone" name="supervisorPhone" label="Supervisor Phone" type="tel" inputFormat="phone" placeholder="Enter supervisor phone" />
            </FormGrid>
          </FormSection>
          <FormSection id="sectionPlacementTerm" title="Term And Hours" icon={<Icon as={Briefcase} />} level="secondary">
            <FormGrid cols={2}>
              <FormSelect control={control} id="ddlPlacementTerm" name="term" label="Term" placeholder="Select term" options={TERM_OPTIONS} searchable={false} required />
              <FormSpan>
                <FormGrid cols={2}>
                  <FormTextField control={control} id="dtpPlacementStart" name="start" label="Start Date" type="date" placeholder="Select start date" required />
                  <FormTextField control={control} id="dtpPlacementEnd" name="end" label="End Date" type="date" placeholder="Select end date" required />
                </FormGrid>
              </FormSpan>
              <FormTextField control={control} id="txtWeeklyTarget" name="weeklyTarget" label="Weekly Hours Target" type="number" placeholder="Enter weekly hours target" min={INTERNSHIP_FIELD_LIMITS.hoursMin} max={INTERNSHIP_FIELD_LIMITS.weeklyMax} endSymbol="Hours" required />
              <FormTextField control={control} id="txtTotalTarget" name="totalTarget" label="Total Hours Target" type="number" placeholder="Enter total hours target" min={INTERNSHIP_FIELD_LIMITS.hoursMin} max={INTERNSHIP_FIELD_LIMITS.totalMax} endSymbol="Hours" required />
              <FormSpan>
                <FormTextarea control={control} id="txtaPlacementGoals" name="goals" label="Goals" placeholder="Enter goals" rows={3} maxLength={INTERNSHIP_FIELD_LIMITS.goals} />
              </FormSpan>
            </FormGrid>
          </FormSection>
        </Form>
        <Show when={addingSite}>
          <SecondaryCard id="cardAddSite" title="Add New Site" description="The site is added to Settings > Internship Sites; complete its supervisor there later.">
            <Stack gap={3}>
              <FormGrid cols={2}>
                <FormTextField control={siteForm.control} id="txtNewSiteName" name="name" label="Site Name" placeholder="Enter site name" maxLength={INTERNSHIP_FIELD_LIMITS.name} autoFocus required />
                <FormSelect control={siteForm.control} id="ddlNewSiteType" name="type" label="Site Type" placeholder="Select site type" options={SITE_TYPE_OPTIONS} searchable={false} required />
                <FormSpan>
                  <FormTextField control={siteForm.control} id="txtNewSiteAddress" name="address" label="Address" placeholder="Enter address" maxLength={INTERNSHIP_FIELD_LIMITS.address} required />
                </FormSpan>
              </FormGrid>
              <Row justify="end" gap={2}>
                <Button id="btnSaveNewSite" size="sm" startIcon={<Icon as={Save} />} loading={addSite.isPending} onClick={() => { void submitSite() }}>Save</Button>
                <Button id="btnCancelNewSite" size="sm" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setAddingSite(false) }}>Cancel</Button>
              </Row>
            </Stack>
          </SecondaryCard>
        </Show>
      </Stack>
    </Modal>
  )
  //#endregion
}
