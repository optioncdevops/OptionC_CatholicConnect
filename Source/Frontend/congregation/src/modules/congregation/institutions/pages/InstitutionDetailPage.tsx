import { useState, type ReactNode } from 'react'
import { ArrowLeft, Ban, Building2, IdCard, Pencil, RotateCcw, Trash2, UsersRound } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ConfirmDialog, Icon, PageSpinner, Tabs } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useDeleteInstitution, useInstitution, useReopenInstitution } from '../hooks/useInstitutions'
import type { InstitutionDetailTabKey } from '../types/Institution.types'
import { INSTITUTION_DETAIL_TABS, INSTITUTION_PATHS, detailTabFromState, institutionIdFromState } from '../utils/institutionUtils'
import { AdministratorsTab } from './partials/AdministratorsTab'
import { CloseInstitutionModal } from './partials/CloseInstitutionModal'
import { InstitutionProfileTab } from './partials/InstitutionProfileTab'
import { SupportingParishesTab } from './partials/SupportingParishesTab'

const PAGE_TITLE = 'Institution Details'

/** The icon of each tab button, by tab key. */
const TAB_ICONS: Record<InstitutionDetailTabKey, ReactNode> = { profile: <Icon as={IdCard} />, parishes: <Icon as={Building2} />, administrators: <Icon as={UsersRound} /> }

/**
 * Institution Details of the Congregation portal (Institutions phase IN1): the tabs Profile (the owner fields with the diocese of the owning presence, and the institution's own
 * fields, read only), Supporting Parishes (parishes of that diocese) and Administrators; Edit, Close Institution, Reopen and Delete with Read/Write on the menu (the congregation
 * reads only the institutions it owns). The Staff and Documents tabs come with the institution portal (phases IN3 and IN5).
 */
function InstitutionDetail({ id, initialTab }: { id: number; initialTab: InstitutionDetailTabKey }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(INSTITUTION_PATHS.list)
  const institution = useInstitution(id)
  const reopen = useReopenInstitution()
  const remove = useDeleteInstitution()
  //#endregion

  //#region States
  const [tab, setTab] = useState<InstitutionDetailTabKey>(initialTab)
  const [closing, setClosing] = useState(false)
  const [reopening, setReopening] = useState(false)
  const [deleting, setDeleting] = useState(false)
  //#endregion

  //#region Handlers
  const handleConfirmReopen = () => {
    reopen.mutate(id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setReopening(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setReopening(false) },
    })
  }

  const handleConfirmDelete = () => {
    remove.mutate(id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setDeleting(false); void navigate(INSTITUTION_PATHS.list) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setDeleting(false) },
    })
  }
  //#endregion

  //#region Render
  if (institution.isLoading) return <PageSpinner />
  if (institution.error || !institution.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(institution.error)}</Alert>
  const data = institution.data
  const canWrite = access.canWrite && data.canEdit

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={data.code ? `${data.name} (${data.code})` : data.name}
        actions={(
          <Row gap={2}>
            <Show when={canWrite}>
              <Button id="btnEditInstitution" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(INSTITUTION_PATHS.edit, { state: { id } }) }}>Edit</Button>
            </Show>
            <Show when={canWrite && data.isActive}>
              <Button id="btnCloseInstitution" variant="outline" startIcon={<Icon as={Ban} />} onClick={() => { setClosing(true) }}>Close Institution</Button>
            </Show>
            <Show when={canWrite && !data.isActive}>
              <Button id="btnReopenInstitution" variant="outline" startIcon={<Icon as={RotateCcw} />} onClick={() => { setReopening(true) }}>Reopen</Button>
            </Show>
            <Show when={canWrite}>
              <Button id="btnDeleteInstitution" variant="outline" startIcon={<Icon as={Trash2} />} onClick={() => { setDeleting(true) }}>Delete</Button>
            </Show>
            <Button id="btnBackInstitutions" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(INSTITUTION_PATHS.list) }}>Back</Button>
          </Row>
        )}
      />
      <PagePanel>
        <Tabs id="tabsInstitutionDetails" items={INSTITUTION_DETAIL_TABS.map((item) => ({ ...item, icon: TAB_ICONS[item.key] }))} value={tab} onChange={setTab} />
      </PagePanel>
      <Show when={tab === 'profile'}>
        <InstitutionProfileTab institution={data} dioceseName={data.dioceseName} />
      </Show>
      <Show when={tab === 'parishes'}>
        <SupportingParishesTab institutionId={id} dioceseId={data.dioceseId} pageTitle={PAGE_TITLE} canWrite={canWrite} />
      </Show>
      <Show when={tab === 'administrators'}>
        <AdministratorsTab institutionId={id} pageTitle={PAGE_TITLE} />
      </Show>
      <Show when={closing}>
        <CloseInstitutionModal institution={data} pageTitle={PAGE_TITLE} onClose={() => { setClosing(false) }} />
      </Show>
      <ConfirmDialog
        id="dlgReopenInstitution"
        open={reopening}
        title="Reopen Institution"
        message={`Reopen ${data.name}?`}
        confirmLabel="Reopen"
        loading={reopen.isPending}
        onConfirm={handleConfirmReopen}
        onCancel={() => { setReopening(false) }}
      />
      <ConfirmDialog
        id="dlgDeleteInstitution"
        open={deleting}
        title="Delete Institution"
        message={`Delete ${data.name}? This Cannot Be Undone.`}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={handleConfirmDelete}
        onCancel={() => { setDeleting(false) }}
      />
    </Stack>
  )
  //#endregion
}

/** The page of `/institution`: the institution id (and the open tab, `tab`) from `location.state`. */
export default function InstitutionDetailPage() {
  const location = useLocation()
  const id = institutionIdFromState(location.state)
  if (id === undefined) return <Navigate to={INSTITUTION_PATHS.list} replace />
  return <InstitutionDetail key={String(id)} id={id} initialTab={detailTabFromState(location.state) ?? 'profile'} />
}
