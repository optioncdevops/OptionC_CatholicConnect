import { useMemo, useState } from 'react'
import { BookUser, Building2, CalendarClock, Church, HandHeart, Info } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, PageHeader, Stack } from '@app/components/layout'
import { Alert, Badge, Icon, PageSpinner, PrimaryCard, RichTextView, SecondaryCard, TabPanel, Tabs, type TabItem } from '@app/components/ui'
import { formatClockTime, formatDate } from '@app/utilities/dateFormat'
import { useMyParishProfile } from '../hooks/useMyParishProfile'
import type { MyParishClergy, MyParishMassTime, MyParishMinistry, MyParishOfficeDay, MyParishProfileTabKey, MyParishStaff } from '../types/MyParishProfile.types'
import { MY_PARISH_PROFILE_TABS, massWhen, ministryKindName, myParishAddress, myParishPhones, officeHoursByDay } from '../utils/myParishProfileUtils'

const PAGE_TITLE = 'My Parish Profile'
const TABS_ID = 'tabsMyParishProfile'

/** The icon of each tab. */
const TAB_ICONS: Readonly<Record<MyParishProfileTabKey, AppIconComponent>> = { information: Info, clergy: Church, massSchedule: CalendarClock, officeTimings: Building2, ministries: HandHeart, staff: BookUser }

/**
 * My Parish Profile (`/my-parish-profile`, menu "My Family", feature 310, scripts 885 and 887): the signed-in member's parish, read only, in six tabs: the
 * parish information with its history, the parish priest and the clergy, the mass schedule (recurring schedules and dated feasts from today), the parish
 * office timings (kept on Worship Settings: every week day with its hours or "Closed"), the active ministries and the staff directory (contact e-mail only).
 * Each list is one parish's (bounded) and is bound in the browser.
 */
export default function MyParishProfilePage() {
  //#region Hooks
  const profile = useMyParishProfile()
  //#endregion

  //#region States
  const [tab, setTab] = useState<MyParishProfileTabKey>('information')
  //#endregion

  //#region Functions
  const tabs = useMemo<TabItem<MyParishProfileTabKey>[]>(() => MY_PARISH_PROFILE_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={TAB_ICONS[item.key]} /> })), [])
  //#endregion

  //#region Columns
  const clergyColumns = useMemo<ColumnDef<MyParishClergy>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'roleName', header: 'Role', accessorKey: 'roleName' },
  ], [])

  const massColumns = useMemo<ColumnDef<MyParishMassTime>[]>(() => [
    { id: 'typeName', header: 'Type', accessorKey: 'typeName' },
    { id: 'when', header: 'Day Or Date', enableSorting: false, accessorFn: (row) => massWhen(row) },
    { id: 'startsAt', header: 'Time', accessorFn: (row) => formatClockTime(row.startsAt), sortingFn: (a, b) => a.original.startsAt.localeCompare(b.original.startsAt) },
    { id: 'placeName', header: 'Place', accessorKey: 'placeName' },
    { id: 'languageName', header: 'Language', accessorKey: 'languageName' },
    { id: 'description', header: 'Description', enableSorting: false, accessorFn: (row) => row.description ?? '-' },
    { id: 'note', header: 'Note', enableSorting: false, accessorFn: (row) => row.note ?? '-' },
  ], [])

  const officeColumns = useMemo<ColumnDef<MyParishOfficeDay>[]>(() => [
    { id: 'dayName', header: 'Day', accessorKey: 'dayName', enableSorting: false },
    { id: 'hours', header: 'Office Hours', accessorKey: 'hours', enableSorting: false },
  ], [])

  const officeDays = useMemo(() => officeHoursByDay(profile.data?.officeTimings ?? []), [profile.data])

  const ministryColumns = useMemo<ColumnDef<MyParishMinistry>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'kind', header: 'Type', accessorFn: (row) => ministryKindName(row.kind), cell: ({ row }) => <Badge tone="info">{ministryKindName(row.original.kind)}</Badge> },
  ], [])

  const staffColumns = useMemo<ColumnDef<MyParishStaff>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'designation', header: 'Designation', accessorFn: (row) => row.designation ?? '-' },
    { id: 'email', header: 'Email', enableSorting: false, accessorFn: (row) => row.email ?? '-' },
  ], [])
  //#endregion

  //#region Render
  if (profile.isLoading) return <PageSpinner />
  if (profile.error || !profile.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(profile.error)}</Alert>

  const { parish, clergy, massSchedule, ministries, staff } = profile.data

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} description={parish.name} />
      <PrimaryCard id="sectionMyParishProfile">
        <Stack gap={4}>
          <Tabs id={TABS_ID} items={tabs} value={tab} onChange={setTab} />
          <TabPanel tabsId={TABS_ID} tabKey={tab} tabId={tabs.find((item) => item.key === tab)?.id}>
            {tab === 'information' ? (
              <Stack gap={4}>
                <Grid cols={3} gap={4}>
                  <Fact id="txtParishName" label="Parish Name" value={parish.name} />
                  <Fact id="txtParishCode" label="Parish Id" value={parish.code} />
                  <Fact id="txtParishPatron" label="Patron" value={parish.patron} />
                  <Fact id="txtParishDiocese" label="Diocese" value={parish.dioceseName} />
                  <Fact id="txtParishVicariate" label="Deanery" value={parish.vicariateName} />
                  <Fact id="txtParishEstablishedOn" label="Established On" value={formatDate(parish.establishedOn)} />
                  <Fact id="txtParishAddress" label="Address" value={myParishAddress(parish)} />
                  <Fact id="txtParishLandmark" label="Landmark" value={parish.landmark} />
                  <Fact id="txtParishPhone" label="Phone" value={myParishPhones(parish)} />
                  <Fact id="txtParishEmail" label="Email" value={parish.email} />
                  <Fact id="txtParishWebsite" label="Website" value={parish.website} />
                </Grid>
                <SecondaryCard id="sectionParishHistory" title="History">
                  <RichTextView id="txtParishHistory" value={parish.history} emptyText="The parish has not added its history yet." />
                </SecondaryCard>
              </Stack>
            ) : null}
            {tab === 'clergy' ? (
              <DataTable id="tblMyParishClergy" embedded columns={clergyColumns} data={clergy} getRowId={(row) => String(row.id)} columnMenu={false} emptyTitle="No Clergy Found" emptyDescription="The parish has not listed its clergy yet." />
            ) : null}
            {tab === 'massSchedule' ? (
              <DataTable id="tblMyParishMassSchedule" embedded columns={massColumns} data={massSchedule} getRowId={(row) => String(row.id)} columnMenu={false} emptyTitle="No Mass Times Found" emptyDescription="The parish has not published its mass schedule yet." />
            ) : null}
            {tab === 'officeTimings' ? (
              <DataTable id="tblMyParishOfficeTimings" embedded columns={officeColumns} data={officeDays} getRowId={(row) => String(row.dayId)} columnMenu={false} searchable={false} emptyTitle="No Office Timings Found" emptyDescription="The parish has not published its office timings yet." />
            ) : null}
            {tab === 'ministries' ? (
              <DataTable id="tblMyParishMinistries" embedded columns={ministryColumns} data={ministries} getRowId={(row) => `${String(row.kind)}-${String(row.id)}`} columnMenu={false} emptyTitle="No Ministries Found" emptyDescription="The parish has no active ministries." />
            ) : null}
            {tab === 'staff' ? (
              <DataTable id="tblMyParishStaff" embedded columns={staffColumns} data={staff} getRowId={(row) => String(row.id)} columnMenu={false} emptyTitle="No Staff Found" emptyDescription="The parish has not listed its staff yet." />
            ) : null}
          </TabPanel>
        </Stack>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
