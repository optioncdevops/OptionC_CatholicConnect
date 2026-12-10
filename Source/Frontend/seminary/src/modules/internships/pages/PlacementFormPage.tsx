import { useState } from 'react'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { Save, X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Form, FormActions, FormRequiredNote } from '@app/components/formControls'
import { PageHeader, Stack } from '@app/components/layout'
import { Alert, Button, Icon, PageSpinner } from '@app/components/ui'
import { usePlacement } from '../hooks/useInternships'
import { usePlacementForm } from '../hooks/usePlacementForm'
import type { Placement } from '../types/Internships.types'
import { INTERNSHIPS_PATHS, PLACEMENT_STATUS } from '../utils/internshipsUtils'
import { AddSiteCard, PlacementFormSections } from './partials/PlacementFormSections'

/**
 * New Placement (`/add-placement`) and Edit Placement (`/edit-placement`, the id in `location.state`): pages of their own since 2026-12-09 (owner; they were a drawer).
 * Only the Administration group adds a placement, and a placement is edited only while it is Proposed (the API checks both again). After the save the page opens
 * Placement Details; Cancel goes back where the person came from.
 */
export default function PlacementFormPage() {
  //#region Hooks
  const id = (useLocation().state as { id?: number } | null)?.id
  const { data: detail, isLoading, error } = usePlacement(id)
  //#endregion

  //#region Render
  if (id === undefined) return <PlacementForm placement={null} />
  if (isLoading) return <PageSpinner />
  if (error) return <Alert tone="danger" title="Edit Placement">{errorMessage(error)}</Alert>
  const placement = detail?.placement
  if (!placement || !placement.canManage || placement.status !== PLACEMENT_STATUS.proposed) return <Navigate to={placement ? INTERNSHIPS_PATHS.details : INTERNSHIPS_PATHS.list} state={placement ? { id } : undefined} replace />
  return <PlacementForm placement={placement} />
  //#endregion
}

/** The placement form as a page: one form panel with the three sections and the Save | Cancel bar, the Add New Site card below. */
function PlacementForm({ placement }: { placement: Placement | null }) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region States
  // The values the form starts from: a refetch of the placement in the background does not reset what is being typed.
  const [initial] = useState(placement)
  //#endregion

  //#region Form
  const form = usePlacementForm({
    placement: initial,
    open: true,
    onSaved: (savedId) => {
      const target = initial?.id ?? savedId
      void navigate(target ? INTERNSHIPS_PATHS.details : INTERNSHIPS_PATHS.list, { state: target ? { id: target } : undefined, replace: true })
    },
  })
  const cancel = () => { void navigate(initial ? INTERNSHIPS_PATHS.details : INTERNSHIPS_PATHS.list, { state: initial ? { id: initial.id } : undefined }) }
  //#endregion

  //#region Render
  if (!initial && form.lookups && !form.lookups.caller.canManage) return <Navigate to={INTERNSHIPS_PATHS.list} replace />
  return (
    <Stack gap={5}>
      <PageHeader
        id="txtPageTitle"
        title={initial ? `${form.title} · ${initial.seminarianName}` : form.title}
        breadcrumbs={[{ label: 'Internships', to: INTERNSHIPS_PATHS.list }, { label: form.title }]}
      />
      <FormRequiredNote id="txtRequiredNote" />
      <Form id="formPlacement" onSubmit={(e) => { void form.submit(e) }} error={form.error} errorTitle={form.title} dirty={form.isDirty} submitting={form.saving}>
        <PlacementFormSections form={form} editing={Boolean(initial)} />
        <FormActions>
          <Button id="btnSavePlacement" type="submit" startIcon={<Icon as={Save} />} loading={form.saving}>Save</Button>
          <Button id="btnCancelPlacement" variant="outline" startIcon={<Icon as={X} />} onClick={cancel}>Cancel</Button>
        </FormActions>
      </Form>
      <AddSiteCard form={form} />
    </Stack>
  )
  //#endregion
}
