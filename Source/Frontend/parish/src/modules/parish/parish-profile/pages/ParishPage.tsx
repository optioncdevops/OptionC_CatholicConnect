import { useMemo } from 'react'
import type { ColumnDef } from '@tanstack/react-table'
import { BookOpen, CalendarClock, Church, Clock, History, MapPin, NotebookPen, Pencil, UserRound, Users } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable } from '@app/components/dataTable'
import { Grid, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { BentoCell, BentoGrid, DefinitionGrid, IdentityHero, MetricCard, PanelBody, PortalCard } from '@app/components/portal'
import { Alert, Avatar, Badge, Button, EmptyState, Icon, PageSpinner, RichTextView } from '@app/components/ui'
import { RowList, SectionPanel } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { formatClockTime } from '@app/utilities/dateFormat'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { useParishLogo, useParishProfile } from '../hooks/useParishProfile'
import type { ParishMassTime, ParishMinistry, ParishOfficeDay, ParishStaffMember } from '../types/ParishProfile.types'
import {
  clergyRoleTone, establishedYear, massLanguagesLabel, massWhen, ministryKindName, officeHoursByDay, parishAddressLine, parishDateText,
} from '../utils/parishProfileUtils'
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
  const ministries = detail.data.ministries ?? []
  const staff = detail.data.staff ?? []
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
      <SectionPanel>
        <PanelBody>
          <BentoGrid>
            <BentoCell span={7}>
              <IdentityHero id="cardParishBanner" name={parish.name} imageSrc={logoUrl} eyebrow={joinFilled([parish.dioceseName, parish.vicariateName], ' \u00b7 ')} place={parishAddressLine(parish)} placeIcon={<Icon as={MapPin} size="sm" />}>
                <Show when={parish.code}><Badge tone="neutral">{`Id: ${parish.code}`}</Badge></Show>
                <Show when={year}><Badge tone="gold">{`Est. ${year}`}</Badge></Show>
                <Show when={parish.patron}><Badge tone="primary">{`Patron: ${parish.patron}`}</Badge></Show>
                <Show when={languages}><Badge tone="info">{languages}</Badge></Show>
              </IdentityHero>
            </BentoCell>
            <BentoCell span={5}>
              <PortalCard id="cardParishGlance" title="Parish At A Glance" description="What the parish offers today" icon={<Icon as={Church} size="md" />}>
                <Grid cols={4}>
                  <MetricCard id="crdParishMassTimes" label="Mass Times" value={intToText(massSchedule.length)} zero={massSchedule.length === 0} icon={<Icon as={CalendarClock} size="md" />} />
                  <MetricCard id="crdParishMinistries" label="Ministries" value={intToText(ministries.length)} zero={ministries.length === 0} icon={<Icon as={Users} size="md" />} />
                  <MetricCard id="crdParishClergy" label="Clergy" value={intToText(clergy.length)} zero={clergy.length === 0} icon={<Icon as={UserRound} size="md" />} />
                  <MetricCard id="crdParishStaff" label="Staff" value={intToText(staff.length)} zero={staff.length === 0} icon={<Icon as={BookOpen} size="md" />} />
                </Grid>
              </PortalCard>
            </BentoCell>

            <ParishPastorMessageCard message={detail.data.pastorMessage} pastorName={parish.pastorName} />

            <BentoCell span={7}>
              <PortalCard id="cardParishInformation" title="Parish Information" description="Identity, key dates and how to reach the parish" icon={<Icon as={Church} size="md" />}>
                <DefinitionGrid
                  columns={3}
                  items={[
                    ...(parish.code ? [{ id: 'txtParishCode', label: 'Parish Id', value: parish.code }] : []),
                    { id: 'txtParishPatron', label: 'Patron', value: parish.patron },
                    { id: 'txtParishDiocese', label: 'Diocese', value: parish.dioceseName },
                    { id: 'txtParishVicariate', label: 'Deanery', value: parish.vicariateName },
                    { id: 'txtParishPastor', label: 'Parish Priest', value: parish.pastorName },
                    { id: 'txtParishLandmark', label: 'Landmark', value: parish.landmark },
                    { id: 'txtParishEstablishmentDate', label: 'Establishment Date', value: parishDateText(parish.establishedOn) },
                    { id: 'txtParishStartDate', label: 'Start Date', value: parishDateText(parish.startedOn) },
                    { id: 'txtParishAddress', label: 'Address', value: parishAddressLine(parish) },
                    { id: 'txtParishLandline', label: 'Phone (Landline)', value: parish.landline },
                    { id: 'txtParishMobile', label: 'Mobile Number', value: parish.mobile },
                    { id: 'txtParishEmail', label: 'Email', value: parish.email },
                    { id: 'txtParishWebsite', label: 'Website', value: parish.website },
                  ]}
                />
              </PortalCard>
            </BentoCell>
            <BentoCell span={5}>
              <PortalCard id="cardParishClergy" title="Parish Priest And Clergy" description="Who serves the parish" icon={<Icon as={UserRound} size="md" />}>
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
              </PortalCard>
            </BentoCell>

            <BentoCell span={7}>
              <PortalCard id="cardParishMassSchedule" title="Mass Schedule" description="When the parish gathers for Mass" icon={<Icon as={CalendarClock} size="md" />}>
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
              </PortalCard>
            </BentoCell>
            <BentoCell span={5}>
              <PortalCard
                id="cardParishOfficeTimings"
                title="Office Timings"
                description="When the parish office is open"
                icon={<Icon as={Clock} size="md" />}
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
              </PortalCard>
            </BentoCell>

            <BentoCell span={6}>
              <PortalCard id="cardParishMinistries" title="Ministries" description="The active ministries of the parish" icon={<Icon as={Users} size="md" />}>
                <DataTable
                  id="tblParishMinistries"
                  embedded
                  columns={ministryColumns}
                  data={ministries}
                  getRowId={(row) => `${String(row.kind)}-${String(row.id)}`}
                  columnMenu={false}
                  hidePrint
                  emptyTitle="No Ministries Found"
                  emptyDescription="The parish has no active ministries."
                />
              </PortalCard>
            </BentoCell>
            <BentoCell span={6}>
              <ParishClusterSection pageTitle={PAGE_TITLE} />
            </BentoCell>

            <BentoCell span={12}>
              <PortalCard id="cardParishStaff" title="Staff Directory" description="The active staff of the parish" icon={<Icon as={BookOpen} size="md" />}>
                <DataTable
                  id="tblParishStaff"
                  embedded
                  columns={staffColumns}
                  data={staff}
                  getRowId={(row) => String(row.id)}
                  columnMenu={false}
                  hidePrint
                  emptyTitle="No Staff Found"
                  emptyDescription="The active staff of the parish appear here."
                />
              </PortalCard>
            </BentoCell>

            <Show when={hasHistory}>
              <BentoCell span={parish.notes ? 8 : 12}>
                <PortalCard id="cardParishHistory" title="History" description="The story of the parish" icon={<Icon as={History} size="md" />}>
                  <RichTextView id="txtParishHistory" value={parish.history} emptyText="The parish has not added its history yet." />
                </PortalCard>
              </BentoCell>
              <Show when={parish.notes}>
                <BentoCell span={4}>
                  <PortalCard id="cardParishNotes" title="Notes" description="Remarks kept with the record" icon={<Icon as={NotebookPen} size="md" />}>
                    <Text id="txtParishNotes">{parish.notes ?? '-'}</Text>
                  </PortalCard>
                </BentoCell>
              </Show>
            </Show>

            <BentoCell span={12}>
              <PortalCard id="cardParishPastorHistory" title="Pastor History" description="The priests who have served the parish, newest first" icon={<Icon as={CalendarClock} size="md" />}>
                <PastorHistoryTable />
              </PortalCard>
            </BentoCell>
          </BentoGrid>
        </PanelBody>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
