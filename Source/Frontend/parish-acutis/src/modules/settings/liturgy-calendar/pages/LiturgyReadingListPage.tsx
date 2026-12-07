import { useState } from 'react'
import { CalendarDays, List, Plus, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { notify } from '@app/components/feedback'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Button, ButtonNavbar, ConfirmDialog, Icon, type ButtonNavbarItem } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteLiturgyReading } from '../hooks/useLiturgyReadings'
import type { LiturgyView } from '../types/LiturgyReading.types'
import { LITURGY_PATHS, toLiturgyView } from '../utils/liturgyReadingUtils'
import { LiturgyCalendarView } from './partials/LiturgyCalendarView'
import { LiturgyReadingGrid } from './partials/LiturgyReadingGrid'
import { LiturgyReadingModal } from './partials/LiturgyReadingModal'

const PAGE_TITLE = 'Liturgy Calendar'

/** The two views as buttons of the `ButtonNavbar` (the keys are the `LiturgyView` names). */
const VIEW_BUTTONS: ButtonNavbarItem[] = [
  { key: 'calendar', id: 'btnLiturgyViewCalendar', label: 'Calendar', icon: <Icon as={CalendarDays} /> },
  { key: 'grid', id: 'btnLiturgyViewGrid', label: 'Grid', icon: <Icon as={List} /> },
]

/**
 * The liturgy readings (legacy `/liturgy-calendar`): a month calendar or a server-bound grid (the Calendar / Grid buttons at the top of the one panel, which also carries the title band), the popup of a reading with
 * Edit and Delete, and the add form. A Read Only role sees the calendar, the popup and the grid with no Add, Edit or Delete.
 */
export default function LiturgyReadingListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(LITURGY_PATHS.list)
  const remove = useDeleteLiturgyReading()
  //#endregion

  //#region States
  const [view, setView] = useState<LiturgyView>('calendar')
  const [openId, setOpenId] = useState<number>()
  const [deleteId, setDeleteId] = useState<number>()
  //#endregion

  //#region Handlers
  const handleViewChange = (value: string) => { setView(toLiturgyView(value)) }

  const handleEdit = (id: number) => { void navigate(LITURGY_PATHS.edit, { state: { id } }) }

  const handleAddDay = (date: string) => { void navigate(LITURGY_PATHS.add, { state: { date } }) }

  /** Asks first: the popup closes so the confirmation is the only dialog. */
  const handleDelete = (id: number) => {
    setOpenId(undefined)
    setDeleteId(id)
  }

  const handleConfirmDelete = () => {
    if (deleteId === undefined) return
    remove.mutate(deleteId, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setDeleteId(undefined) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setDeleteId(undefined) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={access.canWrite ? (
          <>
            <Button id="btnImportReading" variant="outline" startIcon={<Icon as={Upload} />} onClick={() => { void navigate(LITURGY_PATHS.import) }}>Import Reading</Button>
            <Button id="btnAddReading" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(LITURGY_PATHS.add) }}>Add Reading</Button>
          </>
        ) : undefined}
      />
      <PagePanel>
        <ButtonNavbar id="navLiturgyView" ariaLabel="Choose View" items={VIEW_BUTTONS} value={view} onChange={handleViewChange} />
        <Show when={view === 'calendar'}>
          <LiturgyCalendarView canWrite={access.canWrite} onOpen={setOpenId} onAddDay={handleAddDay} />
        </Show>
        <Show when={view === 'grid'}>
          <LiturgyReadingGrid canWrite={access.canWrite} onOpen={setOpenId} onEdit={handleEdit} onDelete={handleDelete} />
        </Show>
      </PagePanel>
      <LiturgyReadingModal id={openId} canWrite={access.canWrite} onClose={() => { setOpenId(undefined) }} onEdit={handleEdit} onDelete={handleDelete} />
      <ConfirmDialog
        id="dlgDeleteReading"
        open={deleteId !== undefined}
        title="Delete Reading"
        message="Are you sure to delete this Reading? This cannot be undone."
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setDeleteId(undefined) }}
      />
    </Stack>
  )
  //#endregion
}
