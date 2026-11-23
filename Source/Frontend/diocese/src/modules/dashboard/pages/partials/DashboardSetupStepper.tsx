import { Flag } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Badge, Button, Icon } from '@app/components/ui'
import { Panel, StepTrack, type StepTrackItem } from '@app/components/workspace'
import type { DashboardSetupStep } from '../../types/Dashboard.types'

export interface DashboardSetupStepperProps {
  steps: DashboardSetupStep[]
  /** The role may add the records the steps ask for (hides the Add buttons otherwise). */
  canAdd: boolean
}

/** Diocese Setup as a step tracker: four numbered steps on one line (a done step a green tick, the first open one highlighted with an Add button). The caller shows it only while a step is open. */
export function DashboardSetupStepper({ steps, canAdd }: DashboardSetupStepperProps) {
  //#region Hooks
  const navigate = useNavigate()
  //#endregion

  //#region Render
  const done = steps.filter((step) => step.done).length
  const nextKey = steps.find((step) => !step.done)?.key
  const items: StepTrackItem[] = steps.map((step) => ({
    key: step.key,
    label: step.label,
    state: step.done ? 'done' : step.key === nextKey ? 'next' : 'todo',
    action: step.done || !canAdd ? undefined : <Button id={`btnSetup${step.key}`} size="md" variant={step.key === nextKey ? 'primary' : 'outline'} onClick={() => { void navigate(step.to) }}>{step.action}</Button>,
  }))
  return (
    <Panel id="pnlDashboardSetup" tone="accent" title="Finish Setting Up Your Diocese" icon={<Icon as={Flag} size="md" />} actions={<Badge tone="gold">{`${String(done)} Of ${String(steps.length)} Done`}</Badge>}>
      <StepTrack id="stepsDashboardSetup" label="Diocese Setup Steps" steps={items} />
    </Panel>
  )
  //#endregion
}
