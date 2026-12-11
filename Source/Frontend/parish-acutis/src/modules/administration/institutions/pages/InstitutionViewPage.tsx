import { useMemo } from 'react'
import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { FormActions } from '@app/components/formControls'
import { Fact, Grid, PageHeader, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, PrimaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useInstitution } from '../hooks/useInstitutions'
import type { InstitutionSupportingParish } from '../types/Institution.types'
import { INSTITUTION_PATHS, addressLine, headLabel, institutionIdFromState, institutionStatusLabel } from '../utils/institutionUtils'

const PAGE_TITLE = 'Institution Details'

/**
 * One institution, read only (`/view-institution`, the id in `location.state`): the owner fields, the institution's own fields, the head (name and job role),
 * the counts and the open supporting parishes. No staff contact data and no action: the owner portals change the record.
 */
export default function InstitutionViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = institutionIdFromState(location.state)
  const view = useInstitution(id)
  //#endregion

  //#region Functions
  const item = view.data?.institution
  const back = () => { void navigate(INSTITUTION_PATHS.list) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<InstitutionSupportingParish>[]>(() => [
    { id: 'parish', header: 'Parish', accessorKey: 'parishName' },
    { id: 'mainParish', header: 'Main Parish', accessorFn: (row) => row.mainParishName ?? '' },
    { id: 'startedOn', header: 'Supporting Since', accessorFn: (row) => formatDate(row.startedOn) },
  ], [])
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={INSTITUTION_PATHS.list} replace />
  if (view.isLoading) return <PageSpinner />
  if (view.error || !item) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(view.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PrimaryCard id="cardInstitution" title={item.name} actions={<Badge tone={item.isActive ? 'success' : 'neutral'} dot>{institutionStatusLabel(item.isActive)}</Badge>}>
        <Grid cols={3}>
          <Fact id="txtDiocese" label="Diocese" value={item.dioceseName} />
          <Fact id="txtCode" label="Code" value={item.code} />
          <Fact id="txtType" label="Type" value={item.institutionTypeName} />
          <Fact id="txtOwnedBy" label="Owned By" value={item.ownerName} />
          <Fact id="txtLocatedIn" label="Located In" value={item.locatedInParishName} />
          <Fact id="txtHead" label="Head" value={headLabel(item.headName, item.headJobRoleName)} />
          <Fact id="txtEstablishedOn" label="Established On" value={formatDate(item.establishedOn)} />
          <Fact id="txtCatholicRecognitionOn" label="Catholic Recognition On" value={formatDate(item.catholicRecognitionOn)} />
          <Fact id="txtClosedOn" label="Closed On" value={formatDate(item.closedOn)} />
          <Fact id="txtStaffCount" label="Current Staff" value={intToText(item.staffCount)} />
          <Fact id="txtSupportingParishCount" label="Supporting Parishes" value={intToText(item.supportingParishCount)} />
          <Fact id="txtDocumentCount" label="Documents" value={intToText(item.documentCount)} />
        </Grid>
        <Show when={item.closedReason}>
          <Fact id="txtClosedReason" label="Closed Reason" value={item.closedReason} multiline />
        </Show>
      </PrimaryCard>

      <PrimaryCard id="cardInstitutionContact" title="Institution Profile">
        <Grid cols={3}>
          <Fact id="txtAddress" label="Address" value={addressLine(item)} />
          <Fact id="txtPhone" label="Phone" value={item.phone} />
          <Fact id="txtEmail" label="Email" value={item.email} />
          <Fact id="txtWebsite" label="Website" value={item.website} />
          <Fact id="txtMotto" label="Motto" value={item.motto} />
        </Grid>
        <Stack gap={4}>
          <Fact id="txtVision" label="Vision" value={item.vision} multiline />
          <Fact id="txtMission" label="Mission" value={item.mission} multiline />
        </Stack>
      </PrimaryCard>

      <DataTable
        id="tblSupportingParishes"
        columns={columns}
        data={view.data?.supportingParishes ?? []}
        getRowId={(row) => String(row.parishId)}
        searchable={false}
        emptyTitle="No Supporting Parishes"
        emptyDescription="No parish supports this institution."
      />

      <FormActions>
        <Button startIcon={<Icon as={ArrowLeft} />} id="btnBackToInstitutions" variant="outline" onClick={back}>Back</Button>
      </FormActions>
    </Stack>
  )
  //#endregion
}
