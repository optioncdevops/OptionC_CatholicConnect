import { useNavigate } from 'react-router-dom'
import { Building2, ChevronDown, CircleCheck } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { Row, Show, Text } from '@app/components/layout'
import { Button, Icon, MenuDropdown, type MenuItemDef } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useChooseSeminary, useMySeminaries } from '../hooks/usePortalShell'

/** The controls of the Seminary Portal in the top bar: the owner of the seminary and the seminary switcher (people linked to two or more seminaries). */
export function PortalHeaderActions() {
  //#region Hooks
  const navigate = useNavigate()
  const user = useSession((state) => state.user)
  const { data: seminaries = [] } = useMySeminaries()
  const choose = useChooseSeminary()
  //#endregion

  //#region Functions
  const current = seminaries.find((seminary) => seminary.seminaryId === user?.dioceseId)
  //#endregion

  //#region Handlers
  const handleChoose = (seminaryId: number) => {
    choose.mutate(seminaryId, {
      onSuccess: (result) => { notify.result('Switch Seminary', result); void navigate('/') },
      onError: (error) => { notify.failure('Switch Seminary', error) },
    })
  }
  //#endregion

  //#region Menus
  const seminaryItems: MenuItemDef[] = seminaries.map((seminary) => ({
    key: `seminary-${String(seminary.seminaryId)}`, id: `menuItemSeminary${String(seminary.seminaryId)}`, label: seminary.seminaryName,
    icon: <Icon as={seminary.seminaryId === user?.dioceseId ? CircleCheck : Building2} />, disabled: seminary.seminaryId === user?.dioceseId, onSelect: () => { handleChoose(seminary.seminaryId) },
  }))
  //#endregion

  //#region Render
  return (
    <Row gap={2}>
      <Show when={current}>
        <Text size="xs" tone="muted">Owned By {current?.ownerName}</Text>
      </Show>
      <Show when={seminaries.length > 1}>
        <MenuDropdown
          id="menuSeminarySwitch"
          items={seminaryItems}
          header={<Text size="xs" tone="muted">Switch Seminary</Text>}
          render={(props) => <Button id="btnSeminarySwitch" variant="outline" size="sm" startIcon={<Icon as={Building2} />} endIcon={<Icon as={ChevronDown} />} loading={choose.isPending} {...props}>Seminary</Button>}
        />
      </Show>
    </Row>
  )
  //#endregion
}
