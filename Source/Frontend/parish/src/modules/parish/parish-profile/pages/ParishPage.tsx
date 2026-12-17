import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { BookOpen, CalendarClock, Church, Clock, History, NotebookPen, Pencil, UserRound, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, Button, EmptyState, Icon, PageSpinner, PrimaryCard, RichTextView } from '@app/components/ui'
import { RowList } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatClockTime, formatDate } from '@app/utilities/dateFormat'
import { useParishLogo, useParishProfile } from '../hooks/useParishProfile'
import type { ParishMassTime, ParishMinistry, ParishOfficeDay, ParishStaffMember } from '../types/ParishProfile.types'
import {
  clergyRoleTone, establishedYear, massLanguagesLabel, massWhen, ministryKindName, officeHoursByDay, parishAddressLine, parishBannerLine,
} from '../utils/parishProfileUtils'
import { CardHeading } from './partials/CardHeading'
import { ParishClusterSection } from './partials/ParishClusterSection'
import { ParishPastorMessageCard } from './partials/ParishPastorMessageCard'
import { PastorHistoryTable } from './partials/PastorHistoryTable'

const PAGE_TITLE = 'Parish'

/**
 * Parish (legacy `parish-details` and `parish-profile`, one page), laid out after the parish-profile design (2026-12-10, script 890): a banner with the logo,
 * the name, the diocese, deanery and town, the Id, the year of establishment, the patron and the languages of the masses (the quick links to the cards were
 * removed 2026-12-11, owner request); the Message From The Pastor for every reader of the page (script 893, 2026-12-11); then two columns of cards (the parish information, the parish priest and clergy, the mass schedule, the office timings), the ministries beside the cluster,
 * the staff directory, the history and notes when present and the Pastor History grid (`GetPastorHistory`). Everything but the cluster and the pastor history
 * comes in the one `GetParishProfile` call; those lists are one parish's (bounded) and bound in the browser. The office timings are kept on Worship Settings
 * (read only here, with an Edit button for a Worship Settings writer); a Read/Write role of this page gets the Edit Parish button (`/edit-parish`).
 */
export default function ParishPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/parish')
  const worshipSettings = useFeatureAccess('/worship-settings')
  const detail = useParishProfile()
  const logo = useParishLogo(detail.data?.parish.hasLogo)
  const logoUrl = useObjectUrl(logo.data)
  //#endregion

  //#region Handlers
  const openEdit = () => { void navigate('/edit-parish') }
  const openWorshipSettings = () => { void navigate('/worship-settings') }
  //#endregion

  //#region Columns
  const massColumns = useMemo<ColumnDef<ParishMassTime>[]>(() => [
    { id: 'when', header: 'Day Or Date', enableSorting: false, accessorFn: (row) => massWhen(row) },
    { id: 'startsAt', header: 'Time', accessorFn: (row) => formatClockTime(row.startsAt), sortingFn: (a, b) => a.original.startsAt.localeCompare(b.original.startsAt) },
    { id: 'languageName', header: 'Language', accessorKey: 'languageName' },
    { id: 'placeName', header: 'Place', accessorKey: 'placeName' },
  ], [])

  const officeColumns = useMemo<ColumnDef<ParishOfficeDay>[]>(() => [
    { id: 'dayName', header: 'Day', accessorKey: 'dayName', enableSorting: false },
    { id: 'hours', header: 'Office Hours', accessorKey: 'hours', enableSorting: false },
  ], [])

  const ministryColumns = useMemo<ColumnDef<ParishMinistry>[]>(() => [
    { id: 'name', header: 'Ministry', accessorKey: 'name' },
    { id: 'kind', header: 'Category', accessorFn: (row) => ministryKindName(row.kind), cell: ({ row }) => <Badge tone="info">{ministryKindName(row.original.kind)}</Badge> },
  ], [])

  const staffColumns = useMemo<ColumnDef<ParishStaffMember>[]>(() => [
    { id: 'name', header: 'Name', accessorKey: 'name' },
    { id: 'designation', header: 'Designation', accessorFn: (row) => row.designation ?? '-' },
    { id: 'email', header: 'Email', enableSorting: false, accessorFn: (row) => row.email ?? '-' },
  ], [])
  //#endregion

  //#region Render
  if (detail.isLoading) return <PageSpinner />
  if (detail.error || !detail.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(detail.error)}</Alert>

  const { parish, clergy } = detail.data
  const massSchedule = detail.data.massSchedule ?? []
  const officeDays = officeHoursByDay(detail.data.officeTimings)
  const hasHistory = Boolean(parish.history || parish.notes)
  const year = establishedYear(parish)
  const languages = massLanguagesLabel(massSchedule)

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnEditParish" startIcon={<Icon as={Pencil} />} onClick={openEdit}>Edit Parish</Button>
          </Show>
        }
      />

      <PrimaryCard id="cardParishBanner">
        <Row gap={4} wrap>
          <Avatar name={parish.name} src={logoUrl} size="lg" />
          <Stack gap={1}>
            <Text id="txtParishName" as="h2" size="xl" weight="bold">{parish.name}</Text>
            <Text id="txtParishBannerLine" tone="muted">{parishBannerLine(parish)}</Text>
            <Row gap={2} wrap>
              <Show when={parish.code}><Badge tone="neutral">{`Id: ${parish.code}`}</Badge></Show>
              <Show when={year}><Badge tone="gold">{`Est. ${year}`}</Badge></Show>
              <Show when={parish.patron}><Badge tone="primary">{`Patron: ${parish.patron}`}</Badge></Show>
              <Show when={languages}><Badge tone="info">{languages}</Badge></Show>
            </Row>
          </Stack>
        </Row>
      </PrimaryCard>

      <ParishPastorMessageCard message={detail.data.pastorMessage} pastorName={parish.pastorName} />

      <Grid cols="pair-lg" gap={6}>
        <PrimaryCard id="cardParishInformation" title={<CardHeading icon={Church}>Parish Information</CardHeading>}>
          <Grid cols={2}>
            <Show when={parish.code}><Fact id="txtParishCode" label="Parish Id" value={parish.code} /></Show>
            <Fact id="txtParishPatron" label="Patron" value={parish.patron} />
            <Fact id="txtParishDiocese" label="Diocese" value={parish.dioceseName} />
            <Fact id="txtParishVicariate" label="Deanery" value={parish.vicariateName} />
            <Fact id="txtParishPastor" label="Parish Priest" value={parish.pastorName} />
            <Fact id="txtParishEstablishmentDate" label="Establishment Date" value={formatDate(parish.establishedOn)} />
            <Fact id="txtParishStartDate" label="Start Date" value={formatDate(parish.startedOn)} />
            <Fact id="txtParishLandmark" label="Landmark" value={parish.landmark} />
            <Fact id="txtParishAddress" label="Address" value={parishAddressLine(parish)} />
            <Fact id="txtParishLandline" label="Phone (Landline)" value={parish.landline} />
            <Fact id="txtParishMobile" label="Mobile Number" value={parish.mobile} />
            <Fact id="txtParishEmail" label="Email" value={parish.email} />
            <Fact id="txtParishWebsite" label="Website" value={parish.website} />
          </Grid>
        </PrimaryCard>

        <PrimaryCard id="cardParishClergy" title={<CardHeading icon={UserRound}>Parish Priest And Clergy</CardHeading>}>
          {clergy.length === 0 ? (
            <EmptyState compact title="No Parish Priest Or Clergy Assigned." icon={<Icon as={UserRound} size="md" />} />
          ) : (
            <RowList
              id="ParishClergy"
              items={clergy.map((member) => ({
                id: String(member.userId),
                leading: <Avatar name={member.name} size="md" />,
                primary: member.name,
                secondary: member.email,
                action: <Badge tone={clergyRoleTone(member)}>{member.roleName}</Badge>,
              }))}
            />
          )}
        </PrimaryCard>

        <PrimaryCard id="cardParishMassSchedule" title={<CardHeading icon={CalendarClock}>Mass Schedule</CardHeading>}>
          <DataTable
            id="tblParishMassSchedule"
            embedded
            columns={massColumns}
            data={massSchedule}
            getRowId={(row) => String(row.id)}
            columnMenu={false}
            searchable={false}
            hidePrint
            emptyTitle="No Mass Times Found"
            emptyDescription="Mass times added on Mass Schedule appear here."
          />
        </PrimaryCard>

        <PrimaryCard
          id="cardParishOfficeTimings"
          title={<CardHeading icon={Clock}>Office Timings</CardHeading>}
          actions={worshipSettings.canWrite ? <Button id="btnEditOfficeTimings" size="sm" variant="outline" startIcon={<Icon as={Pencil} />} onClick={openWorshipSettings}>Edit Office Timings</Button> : undefined}
        >
          <DataTable
            id="tblParishOfficeTimings"
            embedded
            columns={officeColumns}
            data={officeDays}
            getRowId={(row) => String(row.dayId)}
            columnMenu={false}
            searchable={false}
            hidePrint
            emptyTitle="No Office Timings Added"
            emptyDescription="The opening hours of the parish office are kept on Worship Settings."
          />
        </PrimaryCard>

        <PrimaryCard id="cardParishMinistries" title={<CardHeading icon={Users}>Ministries</CardHeading>}>
          <DataTable
            id="tblParishMinistries"
            embedded
            columns={ministryColumns}
            data={detail.data.ministries ?? []}
            getRowId={(row) => `${String(row.kind)}-${String(row.id)}`}
            columnMenu={false}
            hidePrint
            emptyTitle="No Ministries Found"
            emptyDescription="The parish has no active ministries."
          />
        </PrimaryCard>

        <ParishClusterSection pageTitle={PAGE_TITLE} />
      </Grid>

      <PrimaryCard id="cardParishStaff" title={<CardHeading icon={BookOpen}>Staff Directory</CardHeading>}>
        <DataTable
          id="tblParishStaff"
          embedded
          columns={staffColumns}
          data={detail.data.staff ?? []}
          getRowId={(row) => String(row.id)}
          columnMenu={false}
          hidePrint
          emptyTitle="No Staff Found"
          emptyDescription="The active staff of the parish appear here."
        />
      </PrimaryCard>

      <Show when={hasHistory}>
        <PrimaryCard id="cardParishHistory" title={<CardHeading icon={History}>History</CardHeading>}>
          <Grid cols="2-1" gap={6}>
            <RichTextView id="txtParishHistory" value={parish.history} emptyText="The parish has not added its history yet." />
            <Stack gap={2}>
              <Row gap={2}>
                <Icon as={NotebookPen} />
                <Text weight="bold">Notes</Text>
              </Row>
              <Text id="txtParishNotes">{parish.notes ?? '-'}</Text>
            </Stack>
          </Grid>
        </PrimaryCard>
      </Show>

      <PrimaryCard id="cardParishPastorHistory" title={<CardHeading icon={CalendarClock}>Pastor History</CardHeading>} description="The priests who have served the parish, newest first">
        <PastorHistoryTable />
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
