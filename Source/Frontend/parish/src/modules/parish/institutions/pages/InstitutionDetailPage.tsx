import { useState, type ReactNode } from 'react'
import { ArrowLeft, Ban, Church, IdCard, Pencil, RotateCcw, ShieldCheck } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { notify } from '@app/components/feedback'
import { PageHeader, PagePanel, Row, Show, Stack } from '@app/components/layout'
import { Alert, Button, ButtonNavbar, ConfirmDialog, Icon, PageSpinner } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { useInstitution, useReopenInstitution } from '../hooks/useInstitutions'
import type { InstitutionDetailTabKey, InstitutionListState } from '../types/Institution.types'
import { INSTITUTION_DETAIL_TABS, INSTITUTION_PATHS, detailTabFromState, institutionIdFromState, institutionListStateFrom } from '../utils/institutionUtils'
import { AdministratorsTab } from './partials/AdministratorsTab'
import { CloseInstitutionModal } from './partials/CloseInstitutionModal'
import { InstitutionProfileTab } from './partials/InstitutionProfileTab'
import { SupportingParishesTab } from './partials/SupportingParishesTab'

const PAGE_TITLE = 'Institution Details'

/** The icon at the end of each tab button, by tab key. */
const TAB_ICONS: Record<InstitutionDetailTabKey, ReactNode> = { profile: <Icon as={IdCard} />, parishes: <Icon as={Church} />, administrators: <Icon as={ShieldCheck} /> }

/**
 * Institution Details (phase IN1): the tabs Profile (the owner fields and the institution's own fields, read only), Supporting Parishes and Administrators; Edit,
 * Close Institution and Reopen when the parish or one of its missions owns it and the user has Read/Write (decision IN6: an institution of another owner opens read only). The Staff and Documents tabs come with the
 * institution portal (phases IN3 and IN5).
 */
function InstitutionDetail({ id, initialTab, list }: { id: number; initialTab: InstitutionDetailTabKey; list: InstitutionListState }) {
  //#region Hooks
  const navigate = useNavigate()
  const access = useFeatureAccess(INSTITUTION_PATHS.list)
  const institution = useInstitution(id)
  const reopen = useReopenInstitution()
  //#endregion

  //#region States
  const [tab, setTab] = useState<InstitutionDetailTabKey>(initialTab)
  const [closing, setClosing] = useState(false)
  const [reopening, setReopening] = useState(false)
  //#endregion

  //#region Handlers
  const handleConfirmReopen = () => {
    reopen.mutate(id, {
      onSuccess: (result) => { notify.result(PAGE_TITLE, result); setReopening(false) },
      onError: (e) => { notify.failure(PAGE_TITLE, e); setReopening(false) },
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
              <Button id="btnEditInstitution" variant="outline" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate(INSTITUTION_PATHS.edit, { state: { id, list } }) }}>Edit</Button>
            </Show>
            <Show when={canWrite && data.isActive}>
              <Button id="btnCloseInstitution" variant="outline" startIcon={<Icon as={Ban} />} onClick={() => { setClosing(true) }}>Close Institution</Button>
            </Show>
            <Show when={canWrite && !data.isActive}>
              <Button id="btnReopenInstitution" variant="outline" startIcon={<Icon as={RotateCcw} />} onClick={() => { setReopening(true) }}>Reopen</Button>
            </Show>
            <Button id="btnBackInstitutions" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(INSTITUTION_PATHS.list, { state: { list } }) }}>Back</Button>
          </Row>
        )}
      />
      <PagePanel>
        <Show when={!data.canEdit}>
          <Alert tone="info" title="Owned By Another Owner">The owner keeps this institution in its own portal; the parish reads it here.</Alert>
        </Show>
        <ButtonNavbar id="navInstitutionDetails" ariaLabel="Choose Section" items={INSTITUTION_DETAIL_TABS.map((item) => ({ ...item, icon: TAB_ICONS[item.key] }))} value={tab} onChange={setTab} />
        <Show when={tab === 'profile'}>
          <InstitutionProfileTab institution={data} />
        </Show>
        <Show when={tab === 'parishes'}>
          <SupportingParishesTab institutionId={id} pageTitle={PAGE_TITLE} canWrite={canWrite} />
        </Show>
        <Show when={tab === 'administrators'}>
          <AdministratorsTab institutionId={id} pageTitle={PAGE_TITLE} />
        </Show>
      </PagePanel>
      <Show when={closing}>
        <CloseInstitutionModal institution={data} pageTitle={PAGE_TITLE} onClose={() => { setClosing(false) }} />
      </Show>
      <ConfirmDialog
        id="dlgReopenInstitution"
        open={reopening}
        title="Reopen Institution"
        message="Are you sure to reopen this Institution?"
        recordName={data.name}
        confirmLabel="Reopen"
        tone="success"
        loading={reopen.isPending}
        onConfirm={handleConfirmReopen}
        onCancel={() => { setReopening(false) }}
      />
    </Stack>
  )
  //#endregion
}

/** The page of `/institution`: the institution id (and the open tab, `tab`, and where the list was left, `list`) from `location.state`. */
export default function InstitutionDetailPage() {
  const location = useLocation()
  const id = institutionIdFromState(location.state)
  if (id === undefined) return <Navigate to={INSTITUTION_PATHS.list} replace />
  return <InstitutionDetail key={String(id)} id={id} initialTab={detailTabFromState(location.state) ?? 'profile'} list={institutionListStateFrom(location.state)} />
}
