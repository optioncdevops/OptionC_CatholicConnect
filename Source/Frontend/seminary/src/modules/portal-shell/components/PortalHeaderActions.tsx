import { useNavigate } from 'react-router-dom'
import { Bell, BookOpen, Building2, CheckCheck, ChevronDown, Circle, CircleCheck, Inbox, Repeat } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, IconButton, MenuDropdown, type MenuItemDef } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { formatDateTimeMedium } from '@app/utilities/dateFormat'
import { useChooseSeminary, useMarkNotificationRead, useMySeminaries, useNotifications, usePrototypeAccounts, useViewAs } from '../hooks/usePortalShell'

/** How many notifications the bell lists before "View All". */
const BELL_ITEMS = 5

/**
 * The controls of the Seminary Portal in the top bar: the owner of the seminary, the seminary switcher (staff linked to two or more seminaries), the
 * prototype's "View As" switch and the bell with the unread count.
 */
export function PortalHeaderActions() {
  //#region Hooks
  const navigate = useNavigate()
  const user = useSession((state) => state.user)
  const { data: seminaries = [] } = useMySeminaries()
  const { data: accounts = [] } = usePrototypeAccounts()
  const { data: notifications } = useNotifications()
  const choose = useChooseSeminary()
  const viewAs = useViewAs()
  const markRead = useMarkNotificationRead()
  //#endregion

  //#region Functions
  const current = seminaries.find((seminary) => seminary.id === user?.dioceseId)
  const unread = notifications?.unread ?? 0
  //#endregion

  //#region Handlers
  const handleChoose = (seminaryId: number) => {
    choose.mutate(seminaryId, {
      onSuccess: (result) => { notify.result('Switch Seminary', result); void navigate('/') },
      onError: (error) => { notify.failure('Switch Seminary', error) },
    })
  }
  const handleViewAs = (key: string) => {
    viewAs.mutate(key, {
      onSuccess: (result) => { notify.result('View As', result); void navigate(result.data.needsChoice ? '/choose-seminary' : '/') },
      onError: (error) => { notify.failure('View As', error) },
    })
  }
  const handleOpenNotification = (id: number, to: string) => {
    markRead.mutate(id)
    void navigate(to)
  }
  //#endregion

  //#region Menus
  const seminaryItems: MenuItemDef[] = seminaries.map((seminary) => ({
    key: `seminary-${String(seminary.id)}`, id: `menuItemSeminary${String(seminary.id)}`, label: seminary.name,
    icon: <Icon as={seminary.id === user?.dioceseId ? CircleCheck : Building2} />, disabled: seminary.id === user?.dioceseId, onSelect: () => { handleChoose(seminary.id) },
  }))
  const accountItems: MenuItemDef[] = [
    ...accounts.map((account) => ({
      key: account.key, id: `menuItemViewAs${account.key.replace('-', '')}`, label: `${account.name} · ${account.roleLabel}`,
      icon: <Icon as={account.key === user?.id ? CircleCheck : Circle} />, disabled: account.key === user?.id, onSelect: () => { handleViewAs(account.key) },
    })),
    { key: 'guide', id: 'menuItemPrototypeGuide', label: 'Prototype Guide', icon: <Icon as={BookOpen} />, onSelect: () => { void navigate('/prototype-guide') } },
  ]
  const notificationItems: MenuItemDef[] = [
    ...(notifications?.items ?? []).slice(0, BELL_ITEMS).map((item) => ({
      key: `notification-${String(item.id)}`, id: `menuItemNotification${String(item.id)}`, label: item.text,
      icon: <Icon as={item.read ? CircleCheck : Circle} />, onSelect: () => { handleOpenNotification(item.id, item.to) },
    })),
    { key: 'all', id: 'menuItemViewAllNotifications', label: 'View All', icon: <Icon as={Inbox} />, onSelect: () => { void navigate('/notifications') } },
    { key: 'read', id: 'menuItemMarkAllRead', label: 'Mark All As Read', icon: <Icon as={CheckCheck} />, disabled: unread === 0, onSelect: () => { markRead.mutate(null) } },
  ]
  //#endregion

  //#region Render
  return (
    <Row gap={2}>
      <Show when={current}>
        <Text size="xs" tone="muted">Owned By {current?.owner}</Text>
      </Show>
      <Show when={seminaries.length > 1}>
        <MenuDropdown
          id="menuSeminarySwitch"
          items={seminaryItems}
          header={<Text size="xs" tone="muted">Switch Seminary</Text>}
          render={(props) => <Button id="btnSeminarySwitch" variant="outline" size="sm" startIcon={<Icon as={Building2} />} endIcon={<Icon as={ChevronDown} />} loading={choose.isPending} {...props}>Seminary</Button>}
        />
      </Show>
      <MenuDropdown
        id="menuViewAs"
        items={accountItems}
        header={(
          <Stack gap={1}>
            <Badge tone="gold">Prototype</Badge>
            <Text size="xs" tone="muted">View the portal as another person; the menu, Dashboard and buttons follow the role.</Text>
          </Stack>
        )}
        render={(props) => <Button id="btnViewAs" variant="secondary" size="sm" startIcon={<Icon as={Repeat} />} loading={viewAs.isPending} {...props}>Prototype: View As</Button>}
      />
      <MenuDropdown
        id="menuNotifications"
        items={notificationItems}
        header={<Text size="sm" weight="semibold">Notifications{notifications?.items[0] ? ` · Latest ${formatDateTimeMedium(notifications.items[0].at)}` : ''}</Text>}
        render={(props) => <IconButton id="ibtnNotifications" label={`Notifications, ${String(unread)} Unread`} icon={<Icon as={Bell} size="md" />} badge={unread} {...props} />}
      />
    </Row>
  )
  //#endregion
}
