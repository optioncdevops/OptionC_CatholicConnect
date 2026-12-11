import { Briefcase, MapPin, Plus, Save, UserRound, X } from '@app/components/icons/fontAwesome'
import { FormActions, FormGrid, FormSection, FormSelect, FormSpan, FormTextarea, FormTextField } from '@app/components/formControls'
import { Row, Show, Stack } from '@app/components/layout'
import { Button, Icon, SecondaryCard } from '@app/components/ui'
import type { PlacementFormState } from '../../hooks/usePlacementForm'
import { METHOD_OPTIONS, TERM_OPTIONS, siteOptions, toOptions } from '../../utils/internshipsUtils'
import { INTERNSHIP_FIELD_LIMITS } from '../../validators/Internships.validator'

export interface PlacementFormSectionsProps {
  form: PlacementFormState
  /** The placement being edited keeps its seminarian. */
  editing: boolean
}

/** The three sections of the placement form: Seminarian And Site (with the Add New Site link), Supervisor, and Term And Hours. */
export function PlacementFormSections({ form, editing }: PlacementFormSectionsProps) {
  const { control, lookups, sites, types } = form
  //#region Render
  return (
    <>
      <FormSection id="sectionPlacementSite" title="Seminarian And Site" icon={<Icon as={MapPin} />}>
        <FormGrid cols={4}>
          <FormSelect control={control} id="ddlPlacementSeminarian" name="seminarianId" label="Seminarian" placeholder="Select seminarian" options={toOptions(lookups?.seminarians ?? [])} disabled={editing} required />
          <FormSelect control={control} id="ddlPlacementSite" name="siteId" label="Site" placeholder="Select site" options={siteOptions(sites, types)} required />
          <Show when={lookups?.caller.canManage}>
            <FormSpan>
              <Row>
                <Button id="btnShowAddSite" variant="ghost" size="xs" startIcon={<Icon as={Plus} />} onClick={form.toggleAddingSite}>Add New Site</Button>
              </Row>
            </FormSpan>
          </Show>
        </FormGrid>
      </FormSection>
      <FormSection id="sectionPlacementSupervisor" title="Supervisor" icon={<Icon as={UserRound} />} description="Filled in from the site; it can be changed. Left blank, the site's supervisor is used.">
        <FormGrid cols={4}>
          <FormTextField control={control} id="txtSupervisorName" name="supervisorName" label="Supervisor Name" placeholder="Enter supervisor name" maxLength={INTERNSHIP_FIELD_LIMITS.name} />
          <FormSelect control={control} id="ddlEvaluationMethod" name="evaluationMethod" label="Evaluation Method" placeholder="Select evaluation method" options={METHOD_OPTIONS} searchable={false} hint="Parish Portal: the supervisor works in the Parish Portal. Emailed Link: a secure link by e-mail. External Evaluation: the Admin records the evaluation received." required />
          <FormTextField control={control} id="txtSupervisorEmail" name="supervisorEmail" label="Supervisor Email" type="email" placeholder="Enter supervisor email" maxLength={INTERNSHIP_FIELD_LIMITS.email} />
          <FormTextField control={control} id="txtSupervisorPhone" name="supervisorPhone" label="Supervisor Phone" type="tel" inputFormat="phone" placeholder="Enter supervisor phone" />
        </FormGrid>
      </FormSection>
      <FormSection id="sectionPlacementTerm" title="Term And Hours" icon={<Icon as={Briefcase} />}>
        <FormGrid cols={4}>
          <FormSelect control={control} id="ddlPlacementTerm" name="term" label="Term" placeholder="Select term" options={TERM_OPTIONS} searchable={false} />
          <FormTextField control={control} id="txtHoursPerWeek" name="hoursPerWeek" label="Hours Per Week" type="number" placeholder="Enter hours per week" min={INTERNSHIP_FIELD_LIMITS.hoursMin} max={INTERNSHIP_FIELD_LIMITS.weeklyMax} endSymbol="Hours" />
          <FormTextField control={control} id="dtpPlacementStart" name="start" label="Start Date" type="date" placeholder="Select start date" required />
          <FormTextField control={control} id="dtpPlacementEnd" name="end" label="End Date" type="date" placeholder="Select end date" required />
          <FormSpan>
            <FormTextarea control={control} id="txtaPlacementGoals" name="goals" label="Goals" placeholder="Enter goals" rows={3} maxLength={INTERNSHIP_FIELD_LIMITS.goals} />
          </FormSpan>
        </FormGrid>
      </FormSection>
    </>
  )
  //#endregion
}

/** The Add New Site card, shown after Add New Site is chosen: it adds the site to Settings and selects it on the placement. It sits outside the placement form. */
export function AddSiteCard({ form }: { form: PlacementFormState }) {
  const { siteForm, types } = form
  //#region Render
  return (
    <Show when={form.addingSite}>
      <SecondaryCard id="cardAddSite" title="Add New Site" description="The site is added to Settings > Internship Sites; complete its supervisor there later.">
        <Stack gap={3}>
          <FormGrid cols={4}>
            <FormTextField control={siteForm.control} id="txtNewSiteName" name="name" label="Site Name" placeholder="Enter site name" maxLength={INTERNSHIP_FIELD_LIMITS.siteName} autoFocus required />
            <FormSelect control={siteForm.control} id="ddlNewSiteType" name="placementTypeId" label="Site Type" placeholder="Select site type" options={toOptions(types)} searchable={false} required />
            <FormSpan>
              <FormTextField control={siteForm.control} id="txtNewSiteAddress" name="address" label="Address" placeholder="Enter address" maxLength={INTERNSHIP_FIELD_LIMITS.address} />
            </FormSpan>
          </FormGrid>
          <FormActions variant="inline">
            <Button id="btnSaveNewSite" size="sm" startIcon={<Icon as={Save} />} loading={form.savingSite} onClick={() => { void form.submitSite() }}>Save</Button>
            <Button id="btnCancelNewSite" size="sm" variant="outline" startIcon={<Icon as={X} />} onClick={form.closeAddingSite}>Cancel</Button>
          </FormActions>
        </Stack>
      </SecondaryCard>
    </Show>
  )
  //#endregion
}
