import { useEffect, useState, type ReactNode } from 'react'
import { ClipboardCheck, CreditCard } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Show, Stack } from '@app/components/layout'
import { Button, ButtonNavbar, ConfirmDialog, Icon, Modal } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useDashboardFailedDonations, useDashboardWishlistCount } from '../../hooks/useDashboard'
import { noticeKey, useDashboardNotices } from '../../hooks/useDashboardNotices'
import { DASHBOARD_MESSAGES, DASHBOARD_PATHS, FAILED_LIST_IDS } from '../../utils/dashboardUtils'
import { FailedDonationsDialogTable } from './FailedDonationsDialogTable'

interface DonorSessionDialogsProps {
  pageTitle: string
}

type FailedTab = 'online' | 'cheques'

const TABS: { key: FailedTab; id: string; label: string; icon: ReactNode }[] = [
  { key: 'online', id: 'tabFailedOnlineDonations', label: 'Online Donations', icon: <Icon as={CreditCard} /> },
  { key: 'cheques', id: 'tabFailedInhandChecks', label: 'Inhand Checks', icon: <Icon as={ClipboardCheck} /> },
]

/** The check of a list: is there at least one row (the first page of one row tells). */
const CHECK_QUERY = { pageNumber: 1, pageSize: 1 } as const

/**
 * The two dialogs the Donor dashboard opens once per sign-in session (legacy, I 1.1): first the failed donations (tabs Online Donations and
 * Inhand Checks) when there is one, then the wishlist question when the wishlist has events. A dialog that has nothing to show is marked
 * as handled at once, so neither list is read again in the same session.
 */
export function DonorSessionDialogs({ pageTitle }: DonorSessionDialogsProps) {
  //#region Hooks
  const navigate = useNavigate()
  const token = useSession((state) => state.token) ?? ''
  const shown = useDashboardNotices((state) => state.shown)
  const markShown = useDashboardNotices((state) => state.markShown)
  //#endregion

  //#region States
  const [tab, setTab] = useState<FailedTab>('online')
  const failedDue = token !== '' && shown.failedDonations !== noticeKey(token)
  const wishlistDue = token !== '' && shown.wishlist !== noticeKey(token)
  const online = useDashboardFailedDonations({ ...CHECK_QUERY, listKind: FAILED_LIST_IDS.online }, failedDue)
  const cheques = useDashboardFailedDonations({ ...CHECK_QUERY, listKind: FAILED_LIST_IDS.cheque }, failedDue)
  const wishlist = useDashboardWishlistCount(wishlistDue)
  const failedChecked = online.isSuccess && cheques.isSuccess
  const onlineCount = online.data?.totalCount ?? 0
  const chequeCount = cheques.data?.totalCount ?? 0
  const showFailed = failedDue && failedChecked && onlineCount + chequeCount > 0
  const showWishlist = !failedDue && wishlistDue && wishlist.isSuccess && wishlist.data > 0
  const firstTab: FailedTab = onlineCount > 0 ? 'online' : 'cheques'
  const activeTab: FailedTab = (tab === 'online' ? onlineCount : chequeCount) > 0 ? tab : firstTab
  //#endregion

  //#region Effects
  // An empty list is handled at once: nothing to show in this session.
  useEffect(() => {
    if (failedDue && failedChecked && onlineCount + chequeCount === 0) markShown('failedDonations', token)
  }, [failedDue, failedChecked, onlineCount, chequeCount, markShown, token])

  useEffect(() => {
    if (!failedDue && wishlistDue && wishlist.isSuccess && wishlist.data === 0) markShown('wishlist', token)
  }, [failedDue, wishlistDue, wishlist.isSuccess, wishlist.data, markShown, token])
  //#endregion

  //#region Handlers
  const closeFailed = () => { markShown('failedDonations', token) }
  const reviewWishlist = () => { markShown('wishlist', token); void navigate(DASHBOARD_PATHS.wishlist) }
  const closeWishlist = () => { markShown('wishlist', token) }
  //#endregion

  //#region Render
  return (
    <>
      <Modal
        id="dlgFailedDonations"
        open={showFailed}
        onClose={closeFailed}
        title="Failed Donations"
        size="xl"
        footer={<Button id="btnCloseFailedDonations" variant="outline" onClick={closeFailed}>Close</Button>}
      >
        <Stack gap={4}>
          <ButtonNavbar id="navFailedDonations" ariaLabel="Choose Donation Type" items={TABS} value={activeTab} onChange={setTab} />
          <Show when={activeTab === 'online'}>
            <FailedDonationsDialogTable listKind={FAILED_LIST_IDS.online} pageTitle={pageTitle} />
          </Show>
          <Show when={activeTab === 'cheques'}>
            <FailedDonationsDialogTable listKind={FAILED_LIST_IDS.cheque} pageTitle={pageTitle} />
          </Show>
        </Stack>
      </Modal>
      <ConfirmDialog
        id="dlgWishlistReview"
        open={showWishlist}
        title="You Have Events In Your Wishlist"
        message={DASHBOARD_MESSAGES.wishlistQuestion}
        confirmLabel="Yes"
        cancelLabel="No"
        onConfirm={reviewWishlist}
        onCancel={closeWishlist}
      />
    </>
  )
  //#endregion
}
