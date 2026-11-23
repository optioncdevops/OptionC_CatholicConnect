import { useNavigate } from 'react-router-dom'
import { Row, Text } from '@app/components/layout'
import { Button, Icon } from '@app/components/ui'
import type { DashboardAction } from '../../hooks/useDashboardActions'

export interface DashboardQuickActionsProps {
  actions: DashboardAction[]
}

/** Quick Actions: a quiet label and one outline button per create shortcut the role may use (the same list as the Add New menu), in a plain row with no panel around it; nothing is drawn when the role may create nothing. */
export function DashboardQuickActions({ actions }: DashboardQuickActionsProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  if (actions.length === 0) return null
  return (
    <Row id="rowDashboardQuickActions" gap={3} wrap>
      <Text weight="semibold" tone="muted">Quick Actions</Text>
      {actions.map((action) => (
        <Button key={action.key} id={`btnQuick${action.key.charAt(0).toUpperCase()}${action.key.slice(1)}`} variant="outline" startIcon={<Icon as={action.icon} />} onClick={() => { void navigate(action.to) }}>{action.label}</Button>
      ))}
    </Row>
  )
  //#endregion
}
