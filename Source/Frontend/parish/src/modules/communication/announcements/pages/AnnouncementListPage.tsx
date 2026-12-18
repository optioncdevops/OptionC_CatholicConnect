import { useMemo, useState } from 'react'
import { Eye, History, Megaphone, Pencil, Plus, Trash2 } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import type { ColumnDef } from '@tanstack/react-table'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { DataTable, INITIAL_TABLE_STATE, actionsColumn, type TableState } from '@app/components/dataTable'
import { notify } from '@app/components/feedback'
import { DatePicker, type DateRange } from '@app/components/formControls'
import { PageHeader, Show, Stack, Text } from '@app/components/layout'
import { PanelBody, TabbedPanel } from '@app/components/portal'
import { Alert, Badge, Button, ConfirmDialog, Icon } from '@app/components/ui'
import { SectionPanel } from '@app/components/workspace'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDate } from '@app/utilities/dateFormat'
import { intToText } from '@app/utilities/valueConvert'
import { useAnnouncements, useDeleteAnnouncement } from '../hooks/useAnnouncements'
import type { AnnouncementRow } from '../types/Announcement.types'
import { ANNOUNCEMENT_RANGE_MAX_DAYS, clampAnnouncementRange, previousAnnouncementRange, toAnnouncementQuery } from '../utils/announcementUtils'
import { AnnouncementViewDialog } from './partials/AnnouncementViewDialog'

const PAGE_TITLE = 'Announcements'

type AnnouncementTab = 'current' | 'previous'

/** The two views of the list: what is running now, and what ended in a chosen date range. */
const ANNOUNCEMENT_TABS = [
  { key: 'current', id: 'tabCurrentAnnouncements', label: 'Current', icon: Megaphone },
  { key: 'previous', id: 'tabPreviousAnnouncements', label: 'Previous', icon: History },
] as const satisfies readonly { key: AnnouncementTab; id: string; label: string; icon: unknown }[]

/**
 * Announcements (legacy `announcement`): the announcements the signed-in user may see, the parish's own and the diocese's addressed to the parish level, the
 * current ones by default or the previous ones of a date range; paged, searched (prefix of the title) and sorted on the server (`dateFrom`, latest first,
 * `title`). Only the author or the Pastor edits or deletes an announcement (P54, P66).
 */
export default function AnnouncementListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess('/announcements')
  const remove = useDeleteAnnouncement()
  //#endregion

  //#region States
  const [state, setState] = useState<TableState>(INITIAL_TABLE_STATE)
  const [tab, setTab] = useState<AnnouncementTab>('current')
  const [range, setRange] = useState<DateRange>({ from: '', to: '' })
  const [viewId, setViewId] = useState<number>()
  const [toDelete, setToDelete] = useState<AnnouncementRow | null>(null)
  const previous = tab === 'previous'
  const { data, isLoading, isFetching, error } = useAnnouncements(toAnnouncementQuery(state, previous ? range : undefined))
  //#endregion

  //#region Handlers
  const changeTab = (next: AnnouncementTab) => {
    const checked = next === 'previous'
    setTab(next)
    if (checked && range.from === '' && range.to === '') setRange(previousAnnouncementRange())
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const changeRange = (value: DateRange) => {
    setRange(clampAnnouncementRange(value))
    setState((current) => ({ ...current, pageIndex: 0 }))
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => {
        notify.result(PAGE_TITLE, result)
        setToDelete(null)
        if (data?.items.length === 1 && state.pageIndex > 0) setState((current) => ({ ...current, pageIndex: current.pageIndex - 1 }))
      },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Columns
  const columns = useMemo<ColumnDef<AnnouncementRow>[]>(() => [
    { id: 'postTo', header: 'Post To', accessorFn: (row) => (row.isDiocese ? `Diocese: ${row.postTo ?? '-'}` : row.postTo ?? '-'), enableSorting: false },
    { id: 'title', header: 'Announcement Title', accessorKey: 'title' },
    { id: 'dateFrom', header: 'Date From', accessorFn: (row) => formatDate(row.dateFrom) },
    { id: 'dateTo', header: 'Date To', accessorFn: (row) => formatDate(row.dateTo), enableSorting: false },
    actionsColumn<AnnouncementRow>((row) => [
      { key: 'view', id: 'menuItemViewAnnouncement', label: 'View', icon: <Icon as={Eye} />, onSelect: () => { setViewId(row.id) } },
      ...(access.canWrite && row.canEdit
        ? [
            { key: 'edit', id: 'menuItemEditAnnouncement', label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { void navigate('/edit-announcement', { state: { id: row.id } }) } },
            { key: 'delete', id: 'menuItemDeleteAnnouncement', label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { setToDelete(row) } },
          ]
        : []),
    ]),
  ], [navigate, access.canWrite])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Show when={access.canWrite}>
            <Button id="btnAddAnnouncement" startIcon={<Icon as={Plus} />} onClick={() => { void navigate('/add-announcement') }}>Add Announcement</Button>
          </Show>
        }
      />
      <SectionPanel>
        <PanelBody>
          <TabbedPanel
            id="tabsAnnouncements"
            items={ANNOUNCEMENT_TABS.map((item) => ({ key: item.key, id: item.id, label: item.label, icon: <Icon as={item.icon} />, badge: item.key === tab && data ? <Badge tone="primary">{intToText(data.totalCount)}</Badge> : undefined }))}
            value={tab}
            onChange={changeTab}
          >
            <Show when={error}>
              <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
            </Show>
            <Show when={previous}>
              <Text id="txtAnnouncementRangeHint" size="sm" tone="muted">{`Announcements that ended in this period. A date range can span at most ${intToText(ANNOUNCEMENT_RANGE_MAX_DAYS)} days after the From date; a later To date is moved back.`}</Text>
            </Show>
            <DataTable
              id="tblAnnouncements"
              embedded
              filters={previous ? (
                <>
                  <DatePicker name="filterAnnouncementDateFrom" label="Date From" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" maxDate={range.to || undefined} value={range.from} onChange={(from) => { changeRange({ ...range, from }) }} />
                  <DatePicker name="filterAnnouncementDateTo" label="Date To" format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" minDate={range.from || undefined} value={range.to} onChange={(to) => { changeRange({ ...range, to }) }} />
                </>
              ) : undefined}
              columns={columns}
              data={data?.items ?? []}
              getRowId={(row) => String(row.id)}
              onRowClick={(row) => { setViewId(row.id) }}
              loading={isLoading || isFetching}
              exportFileName="announcements"
              emptyTitle="No Announcements Found"
              emptyDescription={previous ? 'No announcement ended in this date range. Choose both dates, or a different range.' : 'There is no current announcement for you.'}
              server={{ total: data?.totalCount ?? 0, state, onStateChange: setState }}
            />
          </TabbedPanel>
        </PanelBody>
      </SectionPanel>
      {viewId === undefined ? null : <AnnouncementViewDialog id={viewId} pageTitle={PAGE_TITLE} onClose={() => { setViewId(undefined) }} />}
      <ConfirmDialog
        id="dlgDeleteAnnouncement"
        open={toDelete !== null}
        title="Delete Announcement"
        message="Are you sure to delete this Announcement? This cannot be undone."
        recordName={toDelete?.title}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </Stack>
  )
  //#endregion
}