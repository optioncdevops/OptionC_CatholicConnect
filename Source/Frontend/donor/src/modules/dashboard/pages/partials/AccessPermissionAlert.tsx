import { Text } from '@app/components/layout'
import { Button, Modal } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { noticeKey, useDashboardNotices } from '../../hooks/useDashboardNotices'
import { DASHBOARD_MESSAGES, isLicenceAlertDue } from '../../utils/dashboardUtils'

interface AccessPermissionAlertProps {
  /** The days until the organisation's Donor licence ends (negative when it has ended; null without an end date). */
  daysLeft: number | null | undefined
}

/**
 * The Access Permission Alert of the Admin dashboard (legacy, I 2.2): once per sign-in session, when the organisation's Donor licence ends
 * within 10 days or has ended, with the organisation name of the session.
 */
export function AccessPermissionAlert({ daysLeft }: AccessPermissionAlertProps) {
  //#region Hooks
  const token = useSession((state) => state.token) ?? ''
  const organization = useSession((state) => state.user?.organizationName) ?? ''
  const shown = useDashboardNotices((state) => state.shown.accessPermission)
  const markShown = useDashboardNotices((state) => state.markShown)
  //#endregion

  //#region States
  const open = token !== '' && shown !== noticeKey(token) && isLicenceAlertDue(daysLeft)
  const message = typeof daysLeft === 'number' && daysLeft < 0 ? DASHBOARD_MESSAGES.accessExpired(organization) : DASHBOARD_MESSAGES.accessExpiring(organization, daysLeft ?? 0)
  //#endregion

  //#region Handlers
  const close = () => { markShown('accessPermission', token) }
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgAccessPermissionAlert"
      open={open}
      onClose={close}
      title="Access Permission Alert"
      size="sm"
      footer={<Button id="btnCloseAccessPermissionAlert" variant="outline" onClick={close}>Close</Button>}
    >
      <Text>{message}</Text>
    </Modal>
  )
  //#endregion
}
