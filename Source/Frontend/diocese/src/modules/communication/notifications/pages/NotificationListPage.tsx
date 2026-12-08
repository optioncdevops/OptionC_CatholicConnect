import { useState } from 'react'
import { Church, Plus, School } from '@app/components/icons/fontAwesome'
import { useLocation, useNavigate } from 'react-router-dom'
import { PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Button, ButtonNavbar, Icon } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import type { NotificationRecipientKind } from '../types/Notification.types'
import { NOTIFICATION_PATHS, NOTIFICATION_TITLE, notificationTabFromState } from '../utils/notificationUtils'
import { NOTIFICATION_RECIPIENT_KINDS } from '../validators/Notification.validator'
import { ParishNotificationsTab } from './partials/ParishNotificationsTab'
import { SchoolNotificationsTab } from './partials/SchoolNotificationsTab'

/**
 * The notifications the diocese sent (menu "Notification", feature 51; owner decision O4: one page, two target types), as two tabs: the
 * Schools tab lists the notifications sent to the Catholic schools through the legacy school system, the Parishes tab those sent to the
 * parishes through the Diocese API. The tab to open can come in `location.state` (`{ tab }`), for example after a parish notification was sent;
 * Add Notification opens the add page on the recipient type of the open tab.
 */
export default function NotificationListPage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const access = useFeatureAccess(NOTIFICATION_PATHS.list)
  //#endregion

  //#region States
  const [tab, setTab] = useState<NotificationRecipientKind>(() => notificationTabFromState(location.state))
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={NOTIFICATION_TITLE}
        actions={access.canWrite ? (
          <Button id="btnAddNotification" startIcon={<Icon as={Plus} />} onClick={() => { void navigate(NOTIFICATION_PATHS.add, { state: { tab } }) }}>Add Notification</Button>
        ) : undefined}
      />
      <PagePanel>
        <ButtonNavbar id="navNotifications" ariaLabel="Choose Recipient Type" items={NOTIFICATION_RECIPIENT_KINDS.map((kind) => ({ key: kind.key, id: kind.tabId, label: kind.label, icon: <Icon as={kind.key === 'schools' ? School : Church} /> }))} value={tab} onChange={setTab} />
        <Show when={tab === 'schools'}><SchoolNotificationsTab canWrite={access.canWrite} /></Show>
        <Show when={tab === 'parishes'}><ParishNotificationsTab canWrite={access.canWrite} /></Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
