import { useEffect, useMemo, useState } from 'react'
import { zodResolver } from '@hookform/resolvers/zod'
import { useForm, useWatch } from 'react-hook-form'
import { Briefcase, MapPin, Plus, Save, UserRound, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { Form, FormActions, FormGrid, FormRequiredNote, FormSection, FormSelect, FormSpan, FormTextarea, FormTextField } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Button, Icon, Modal, SecondaryCard } from '@app/components/ui'
import { collectFieldErrorMessages } from '@app/utilities/formErrors'
import { useAddSite, usePlacementLookups, useSavePlacement } from '../../hooks/useInternships'
import type { NewSiteValues, Placement, PlacementFormValues } from '../../types/Internships.types'
import { EMPTY_SITE_VALUES, METHOD_OPTIONS, TERM_OPTIONS, siteOptions, toOptions, toPlacementFormValues, toPlacementInput, toSiteInput } from '../../utils/internshipsUtils'
import { INTERNSHIP_FIELD_LIMITS, newSiteSchema, placementSchema } from '../../validators/Internships.validator'

const TITLE = 'Internships'

export interface PlacementFormModalProps {
  open: boolean
  /** The placement to edit (Proposed only), or null for a new one. */
  placement: Placement | null
  onClose: () => void
  /** A new placement was saved (its id). */
  onSaved?: (id: number) => void
}

/**
 * New Placement / Edit Placement (a drawer): the seminarian, the site (from Settings, or a new site added inline), the supervisor (filled in from the site; blank
 * keeps the site's), how the supervisor evaluates, the term and dates, the weekly hours and the goals. A new placement starts as Proposed.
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
  const siteForm = useForm<NewSiteValues>({ resolver: zodResolver(newSiteSchema), mode: 'onBlur', defaultValues: EMPTY_SITE_VALUES })
  const { reset: resetSite } = siteForm
  const siteId = useWatch({ control, name: 'siteId' })
  const sites = useMemo(() => lookups?.sites ?? [], [lookups])
  const types = lookups?.placementTypes ?? []
  //#endregion

  //#region Effects
  useEffect(() => {
    if (open) {
      reset(toPlacementFormValues(placement))
      resetSite(EMPTY_SITE_VALUES)
      setAddingSite(false)
      setError(undefined)
    }
  }, [open, placement, reset, resetSite])

  // Choosing another site fills in its supervisor (the placement's own supervisor stays while its site is unchanged).
  useEffect(() => {
    const site = sites.find((item) => String(item.id) === siteId)
    if (!site || (placement && String(placement.siteId) === siteId)) return
    setValue('supervisorName', site.supervisorName ?? '')
    setValue('supervisorEmail', site.supervisorEmail ?? '')
    setValue('supervisorPhone', site.supervisorPhone ?? '')
  }, [siteId, sites, placement, setValue])
  //#endregion

  //#region Handlers
  const submit = handleSubmit((values) => {
    setError(undefined)
    save.mutate({ id: placement?.id ?? null, input: toPlacementInput(values) }, {
      onSuccess: (result) => { notify.result(TITLE, result); onClose(); if (!placement && result.data) onSaved?.(result.data) },
      onError: (e) => { setError(errorMessage(e)) },
    })
  }, (errors) => { notify.error(title, collectFieldErrorMessages(errors)) })

  const submitSite = siteForm.handleSubmit((values) => {
    addSite.mutate(toSiteInput(values), {
      onSuccess: (result) => {
        notify.result('Add New Site', result)
        setValue('siteId', String(result.data), { shouldValidate: true })
        setAddingSite(false)
        resetSite(EMPTY_SITE_VALUES)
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
      description={placement ? placement.seminarianName : 'The placement starts as Proposed until the sponsor approves the site.'}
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
              <FormSelect control={control} id="ddlPlacementSeminarian" name="seminarianId" label="Seminarian" placeholder="Select seminarian" options={toOptions(lookups?.seminarians ?? [])} disabled={Boolean(placement)} required />
              <FormSelect control={control} id="ddlPlacementSite" name="siteId" label="Site" placeholder="Select site" options={siteOptions(sites, types)} required />
              <Show when={lookups?.caller.canManage}>
                <FormSpan>
                  <Row>
                    <Button id="btnShowAddSite" variant="ghost" size="xs" startIcon={<Icon as={Plus} />} onClick={() => { setAddingSite((value) => !value) }}>Add New Site</Button>
                  </Row>
                </FormSpan>
              </Show>
            </FormGrid>
          </FormSection>
          <FormSection id="sectionPlacementSupervisor" title="Supervisor" icon={<Icon as={UserRound} />} level="secondary" description="Filled in from the site; it can be changed. Left blank, the site's supervisor is used.">
            <FormGrid cols={2}>
              <FormTextField control={control} id="txtSupervisorName" name="supervisorName" label="Supervisor Name" placeholder="Enter supervisor name" maxLength={INTERNSHIP_FIELD_LIMITS.name} />
              <FormSelect control={control} id="ddlEvaluationMethod" name="evaluationMethod" label="Evaluation Method" placeholder="Select evaluation method" options={METHOD_OPTIONS} searchable={false} hint="Parish Portal: the supervisor works in the Parish Portal. Emailed Link: a secure link by e-mail. External Evaluation: the Admin records the evaluation received." required />
              <FormTextField control={control} id="txtSupervisorEmail" name="supervisorEmail" label="Supervisor Email" type="email" placeholder="Enter supervisor email" maxLength={INTERNSHIP_FIELD_LIMITS.email} />
              <FormTextField control={control} id="txtSupervisorPhone" name="supervisorPhone" label="Supervisor Phone" type="tel" inputFormat="phone" placeholder="Enter supervisor phone" />
            </FormGrid>
          </FormSection>
          <FormSection id="sectionPlacementTerm" title="Term And Hours" icon={<Icon as={Briefcase} />} level="secondary">
            <FormGrid cols={2}>
              <FormSelect control={control} id="ddlPlacementTerm" name="term" label="Term" placeholder="Select term" options={TERM_OPTIONS} searchable={false} />
              <FormTextField control={control} id="txtHoursPerWeek" name="hoursPerWeek" label="Hours Per Week" type="number" placeholder="Enter hours per week" min={INTERNSHIP_FIELD_LIMITS.hoursMin} max={INTERNSHIP_FIELD_LIMITS.weeklyMax} endSymbol="Hours" />
              <FormTextField control={control} id="dtpPlacementStart" name="start" label="Start Date" type="date" placeholder="Select start date" required />
              <FormTextField control={control} id="dtpPlacementEnd" name="end" label="End Date" type="date" placeholder="Select end date" required />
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
                <FormTextField control={siteForm.control} id="txtNewSiteName" name="name" label="Site Name" placeholder="Enter site name" maxLength={INTERNSHIP_FIELD_LIMITS.siteName} autoFocus required />
                <FormSelect control={siteForm.control} id="ddlNewSiteType" name="placementTypeId" label="Site Type" placeholder="Select site type" options={toOptions(types)} searchable={false} required />
                <FormSpan>
                  <FormTextField control={siteForm.control} id="txtNewSiteAddress" name="address" label="Address" placeholder="Enter address" maxLength={INTERNSHIP_FIELD_LIMITS.address} />
                </FormSpan>
              </FormGrid>
              <FormActions variant="inline">
                <Button id="btnSaveNewSite" size="sm" startIcon={<Icon as={Save} />} loading={addSite.isPending} onClick={() => { void submitSite() }}>Save</Button>
                <Button id="btnCancelNewSite" size="sm" variant="outline" startIcon={<Icon as={X} />} onClick={() => { setAddingSite(false) }}>Cancel</Button>
              </FormActions>
            </Stack>
          </SecondaryCard>
        </Show>
      </Stack>
    </Modal>
  )
  //#endregion
}
