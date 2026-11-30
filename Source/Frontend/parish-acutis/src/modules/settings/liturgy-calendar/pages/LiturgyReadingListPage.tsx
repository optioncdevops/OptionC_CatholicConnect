import { useState } from 'react'
import { Plus, Upload } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { notify } from '@app/components/feedback'
import { RadioGroup, toDropdownOptions } from '@app/components/formControls'
import { FilterBar, PageHeader, Show, Stack } from '@app/components/layout'
import { Button, ConfirmDialog, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteLiturgyReading } from '../hooks/useLiturgyReadings'
import type { LiturgyView } from '../types/LiturgyReading.types'
import { LITURGY_PATHS, LITURGY_VIEW_OPTIONS, toLiturgyView } from '../utils/liturgyReadingUtils'
import { LiturgyCalendarView } from './partials/LiturgyCalendarView'
import { LiturgyReadingGrid } from './partials/LiturgyReadingGrid'
import { LiturgyReadingModal } from './partials/LiturgyReadingModal'

const PAGE_TITLE = 'Liturgy Calendar'

/**
 * The liturgy readings (legacy `/liturgy-calendar`): a month calendar or a server-bound grid ("Choose View"), the popup of a reading with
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
      <FilterBar>
        <RadioGroup name="chooseView" label="Choose View" direction="horizontal" options={toDropdownOptions(LITURGY_VIEW_OPTIONS)} value={view} onValueChange={handleViewChange} />
      </FilterBar>
      <Show when={view === 'calendar'}>
        <LiturgyCalendarView canWrite={access.canWrite} onOpen={setOpenId} onAddDay={handleAddDay} />
      </Show>
      <Show when={view === 'grid'}>
        <LiturgyReadingGrid canWrite={access.canWrite} onOpen={setOpenId} onEdit={handleEdit} onDelete={handleDelete} />
      </Show>
      <LiturgyReadingModal id={openId} canWrite={access.canWrite} onClose={() => { setOpenId(undefined) }} onEdit={handleEdit} onDelete={handleDelete} />
      <ConfirmDialog
        id="dlgDeleteReading"
        open={deleteId !== undefined}
        title="Delete Reading"
        message="This Reading Will Be Deleted. This Cannot Be Undone."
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
