import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, Stack } from '@app/components/layout'
import { Alert, Badge, Modal, PageSpinner, SecondaryCard } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { useParishCongregation } from '../../hooks/useReligiousCongregations'
import type { ParishCongregationHouse, ParishCongregationWork } from '../../types/ReligiousCongregation.types'
import {
  CANONICAL_RIGHT_OPTIONS,
  CONGREGATION_TYPE_OPTIONS,
  INSTITUTE_FORM_OPTIONS,
  LINK_KIND_OPTIONS,
  clericalText,
  congregationTitle,
  labelOf,
} from '../../utils/religiousCongregationUtils'

export interface CongregationViewModalProps {
  /** The congregation's presence in the diocese. */
  id: number | undefined
  pageTitle: string
  onClose: () => void
}

/** The active chip of a house or a work. */
const activeBadge = (isActive: boolean) => <Badge tone={isActive ? 'success' : 'neutral'} dot>{isActive ? 'Active' : 'Inactive'}</Badge>

/**
 * The View dialog of the Congregations tab, read only (RC12): the congregation (the master card of Acutis), its presence in the diocese with the diocese's contact, its link to
 * the parish, and its houses and works located in the parish (short, bounded lists: client-side tables).
 */
export function CongregationViewModal({ id, pageTitle, onClose }: CongregationViewModalProps) {
  //#region Hooks
  const detail = useParishCongregation(id)
  //#endregion

  //#region Columns
  const houseColumns = useMemo<ColumnDef<ParishCongregationHouse>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'type', header: 'Type', accessorKey: 'houseTypeName' },
    { id: 'city', header: 'City', accessorFn: (row) => row.city ?? '-' },
    { id: 'establishedOn', header: 'Established On', accessorFn: (row) => formatDate(row.establishedOn) },
    { id: 'active', header: 'Active', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => activeBadge(row.original.isActive) },
  ], [])

  const workColumns = useMemo<ColumnDef<ParishCongregationWork>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'type', header: 'Type', accessorKey: 'workTypeName' },
    { id: 'institution', header: 'Parish Institution', accessorFn: (row) => row.parishInstitutionName ?? '-' },
    { id: 'city', header: 'City', accessorFn: (row) => row.city ?? '-' },
    { id: 'startedOn', header: 'Started On', accessorFn: (row) => formatDate(row.startedOn) },
    { id: 'active', header: 'Active', accessorFn: (row) => (row.isActive ? 'Active' : 'Inactive'), cell: ({ row }) => activeBadge(row.original.isActive) },
  ], [])
  //#endregion

  //#region Render
  const profile = detail.data?.profile
  return (
    <Modal id="dlgViewCongregation" open onClose={onClose} size="xl" title={profile ? congregationTitle(profile) : 'Congregation'}>
      {detail.isLoading ? <PageSpinner /> : null}
      {detail.error || (!detail.isLoading && !detail.data) ? <Alert tone="danger" title={pageTitle}>{errorMessage(detail.error)}</Alert> : null}
      {profile && detail.data ? (
        <Stack gap={4}>
          <SecondaryCard id="cardViewCongregation" title="Congregation">
            <Grid cols={3}>
              <Fact id="txtViewCongregationType" label="Type" value={labelOf(CONGREGATION_TYPE_OPTIONS, profile.congregationType)} />
              <Fact id="txtViewCanonicalRight" label="Canonical Right" value={labelOf(CANONICAL_RIGHT_OPTIONS, profile.canonicalRight)} />
              <Fact id="txtViewInstituteForm" label="Form" value={labelOf(INSTITUTE_FORM_OPTIONS, profile.instituteForm)} />
              <Fact id="txtViewClerical" label="Clerical Or Lay" value={clericalText(profile.isClerical)} />
              <Fact id="txtViewFounder" label="Founder" value={profile.founder} />
              <Fact id="txtViewFounded" label="Founded" value={joinFilled([profile.foundedPlace, profile.foundedYear === null ? null : String(profile.foundedYear)])} />
              <Fact id="txtViewFeastDay" label="Feast Day" value={profile.feastDay} />
              <Fact id="txtViewGeneralate" label="Generalate" value={joinFilled([profile.generalateCity, profile.generalateCountryName])} />
              <Fact id="txtViewWebsite" label="Website" value={profile.website} />
              <Fact id="txtViewCharism" label="Charism" value={profile.charism} multiline />
            </Grid>
          </SecondaryCard>
          <SecondaryCard id="cardViewCongregationHere" title="In The Diocese And The Parish">
            <Grid cols={3}>
              <Fact id="txtViewProvince" label="Province" value={profile.provinceName} />
              <Fact id="txtViewArrivedOn" label="Arrived On" value={formatDate(profile.arrivedOn)} />
              <Fact id="txtViewLink" label="Link" value={profile.linkKind === null ? null : labelOf(LINK_KIND_OPTIONS, profile.linkKind)} />
              <Fact id="txtViewLinkStartedOn" label="Since" value={formatDate(profile.linkStartedOn)} />
              <Fact id="txtViewAgreementValidTo" label="Agreement Valid To" value={formatDate(profile.linkAgreementValidTo)} />
              <Fact id="txtViewContactName" label="Contact Name" value={profile.contactName} />
              <Fact id="txtViewContactEmail" label="Contact Email" value={profile.contactEmail} />
              <Fact id="txtViewContactPhone" label="Contact Phone" value={profile.contactPhone} />
            </Grid>
          </SecondaryCard>
          <DataTable
            id="tblViewCongregationHouses"
            level="secondary"
            columns={houseColumns}
            data={detail.data.houses}
            getRowId={(row) => String(row.id)}
            searchPlaceholder="Search houses..."
            exportFileName="congregation-houses-in-parish"
            emptyTitle="No Houses In This Parish"
          />
          <DataTable
            id="tblViewCongregationWorks"
            level="secondary"
            columns={workColumns}
            data={detail.data.works}
            getRowId={(row) => String(row.id)}
            searchPlaceholder="Search works..."
            exportFileName="congregation-works-in-parish"
            emptyTitle="No Works In This Parish"
          />
        </Stack>
      ) : null}
    </Modal>
  )
  //#endregion
}
