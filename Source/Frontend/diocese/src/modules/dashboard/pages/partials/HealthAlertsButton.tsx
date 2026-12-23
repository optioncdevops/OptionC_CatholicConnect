import { useState } from 'react'
import { Bell } from '@app/components/icons/fontAwesome'
import { Stack } from '@app/components/layout'
import { Badge, Button, EmptyState, Icon, Modal, RowButton } from '@app/components/ui'
import type { HealthAlert, HealthAlertSeverity } from '../../types/HealthDashboard.types'
import { HEALTH_TAB_LABELS, isHealthTabKey, type HealthTabKey } from '../../utils/healthDashboardUtils'

const SEVERITY_LABEL: Record<HealthAlertSeverity, string> = { info: 'Info', warning: 'Warning', error: 'Needs Action' }

export interface HealthAlertsButtonProps {
  alerts: HealthAlert[]
  /** Opens the tab an alert points at. */
  onOpenTab: (tab: HealthTabKey) => void
}

/** The notifications of the header: a button with the number of alerts that opens a list; choosing an alert goes to the tab it belongs to. */
export function HealthAlertsButton({ alerts, onOpenTab }: HealthAlertsButtonProps) {
  //#region States
  const [open, setOpen] = useState(false)
  //#endregion

  //#region Handlers
  const choose = (tab: string) => {
    if (isHealthTabKey(tab)) onOpenTab(tab)
    setOpen(false)
  }
  //#endregion

  //#region Render
  return (
    <>
      <Button id="btnHealthAlerts" variant="outline" startIcon={<Icon as={Bell} />} onClick={() => { setOpen(true) }}>
        Alerts{alerts.length > 0 ? <Badge tone="warning">{alerts.length}</Badge> : null}
      </Button>
      <Modal id="dlgHealthAlerts" open={open} onClose={() => { setOpen(false) }} title="Alerts" description="Items that need the attention of the diocese administrator." size="lg">
        {alerts.length === 0 ? <EmptyState compact title="No Alerts" description="Nothing needs attention for the selected period." /> : (
          <Stack gap={2}>
            {alerts.map((alert) => (
              <RowButton key={alert.key} id={`btnHealthAlert${alert.key}`} wrap label={`${SEVERITY_LABEL[alert.severity]}: ${alert.text}`} trailing={isHealthTabKey(alert.tab) ? HEALTH_TAB_LABELS[alert.tab] : undefined} onClick={() => { choose(alert.tab) }} />
            ))}
          </Stack>
        )}
      </Modal>
    </>
  )
  //#endregion
}
