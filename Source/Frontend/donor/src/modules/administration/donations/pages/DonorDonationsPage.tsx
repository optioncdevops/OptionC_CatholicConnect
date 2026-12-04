import { useMemo, useState } from 'react'
import { ArrowLeft, HandCoins, UserRound } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, type TableState } from '@app/components/dataTable'
import { FormPanel, FormPanelSection } from '@app/components/form/FormPanel'
import { Fact, Grid, Heading, PageHeader, Row, Show, Stack } from '@app/components/layout'
import { Alert, Avatar, Button, Icon, PageSpinner } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatDate } from '@app/utilities/dateFormat'
import { formatMoney } from '@app/utilities/money'
import { formatPhoneDisplay } from '@app/utilities/phoneFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { DonationTotal } from '../components/DonationTotal'
import { useDonationDonorPhoto, useDonorDonations } from '../hooks/useDonations'
import type { DonationRow, DonorDonationsQuery } from '../types/Donation.types'
import { DONATION_PATHS, donationRowKey, donorIdFromState, orDash, toPageQuery, yesNo } from '../utils/donationUtils'

const PAGE_TITLE = 'Donor Donations'

/**
 * The donations of one donor (`/donations/donor`, Admin; legacy `single-donations`; the donor id in `location.state`, reached from the Donation
 * List rows and from Donor Details): the donor block (no state or country when none is stored) and every donation of the donor to the
 * organisation (paid online, cash, gifts with their estimate, approved checks), paged and sorted by date on the server (newest first), with the total.
 */
export default function DonorDonationsPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state: routeState } = useLocation()
  const donorId = donorIdFromState(routeState)
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const query: DonorDonationsQuery = { ...toPageQuery(state), donorId: donorId ?? 0 }
  const { data, isLoading, isFetching, error } = useDonorDonations(query)
  const donor = data?.donor
  const photo = useDonationDonorPhoto(donorId, donor?.hasPhoto)
  const photoUrl = useObjectUrl(photo.data)
  const name = donor ? joinFilled([donor.lastName, donor.firstName]) : ''
  //#endregion

  //#region Handlers
  const handleBack = () => { void navigate(-1) }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<DonationRow>[]>(() => [
    { id: 'eventName', header: 'Event Name', accessorFn: (row) => orDash(row.eventName), enableSorting: false },
    { id: 'organizationName', header: 'Organization Name', accessorFn: (row) => orDash(row.organizationName), enableSorting: false },
    { id: 'groupName', header: 'Group Name', accessorFn: (row) => orDash(row.groupName), enableSorting: false },
    { id: 'date', header: 'Donation Date', accessorFn: (row) => formatDate(row.donatedOn) },
    { id: 'donationType', header: 'Donation Type', accessorFn: (row) => orDash(row.donationTypeName), enableSorting: false },
    { id: 'category', header: 'Category', accessorFn: (row) => orDash(row.categoryName), enableSorting: false },
    { id: 'inKind', header: 'In Kind', accessorFn: (row) => yesNo(row.isInKind), enableSorting: false },
    { id: 'giftName', header: 'Gift Name', accessorFn: (row) => orDash(row.giftName), enableSorting: false },
    { id: 'quantity', header: 'Quantity', accessorFn: (row) => orDash(row.quantity), enableSorting: false, meta: { align: 'right' } },
    { id: 'chequeNumber', header: 'Check Number', accessorFn: (row) => orDash(row.chequeNumber), enableSorting: false },
    { id: 'amount', header: 'Amount', accessorFn: (row) => formatMoney(row.amount), enableSorting: false, meta: { align: 'right' } },
  ], [])
  //#endregion

  //#region Render
  if (donorId === undefined) return <Navigate to={DONATION_PATHS.list} replace />
  if (isLoading) return <PageSpinner />

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnBackDonorDonations" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={handleBack}>Back</Button>}
      />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <FormPanel>
        {donor && (
          <FormPanelSection id="sectionDonorInfo" title="Donor Info" icon={<Icon as={UserRound} />}>
            <Stack gap={4}>
              <Row gap={4}>
                <Avatar name={name} src={photoUrl} size="lg" />
                <Heading id="txtDonorName" level={3}>{name}</Heading>
              </Row>
              <Grid cols={3}>
                <Fact id="txtDonorEmail" label="Email" value={donor.email} />
                <Fact id="txtDonorPhoneNumber" label="Phone Number" value={formatPhoneDisplay(donor.phoneNumber)} />
                <Fact id="txtDonorAddress1" label="Address 1" value={donor.physicalAddress1} />
                <Fact id="txtDonorAddress2" label="Address 2" value={donor.physicalAddress2} />
                <Fact id="txtDonorCity" label="City" value={donor.physicalCity} />
                <Fact id="txtDonorState" label="State" value={donor.physicalStateName} />
                <Fact id="txtDonorZipCode" label="Zip Code" value={donor.physicalZipCode} />
                <Fact id="txtDonorCountry" label="Country" value={donor.physicalCountryName} />
              </Grid>
            </Stack>
          </FormPanelSection>
        )}
        <FormPanelSection id="sectionDonationDetails" title="Donation Details" icon={<Icon as={HandCoins} />}>
          <Stack gap={3}>
            <DataTable
              id="tblDonorDonations"
              level="tertiary"
              columns={columns}
              data={data?.donations.items ?? []}
              getRowId={donationRowKey}
              loading={isLoading || isFetching}
              searchable={false}
              exportFileName="donor-donations"
              emptyTitle="No Donations Found"
              server={{ total: data?.donations.totalCount ?? 0, state, onStateChange: setState }}
            />
            <DonationTotal id="txtTotalDonorDonations" label="Total" amount={data?.donations.totalAmount} />
          </Stack>
        </FormPanelSection>
      </FormPanel>
    </Stack>
  )
  //#endregion
}
