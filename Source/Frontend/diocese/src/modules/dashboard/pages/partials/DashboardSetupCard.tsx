import { CircleCheck, CircleDashed, Plus } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, Button, Icon, PrimaryCard, ProgressRing } from '@app/components/ui'
import type { DashboardSetupStep } from '../../types/Dashboard.types'

export interface DashboardSetupCardProps {
  steps: DashboardSetupStep[]
}

/** The "Set Up Your Diocese" card: one row per step with its state and a link to add the first record. Shown only while a step is open. */
export function DashboardSetupCard({ steps }: DashboardSetupCardProps) {
  //#region Render
  const navigate = useNavigate()
  const done = steps.filter((step) => step.done).length
  const nextKey = steps.find((step) => !step.done)?.key
  return (
    <PrimaryCard id="cardDashboardSetup" title="Set Up Your Diocese">
      <Stack gap={4}>
        <Row gap={4}>
          <ProgressRing value={done} max={steps.length} label={`${String(done)}/${String(steps.length)}`} name="Setup Progress" />
          <Text tone="muted">{`${String(done)} of ${String(steps.length)} steps are complete. Add the first records to bring your dashboard to life.`}</Text>
        </Row>
        <Stack gap={2}>
          {steps.map((step) => (
            <Row key={step.key} gap={3} justify="between">
              <Row gap={2}>
                <Icon as={step.done ? CircleCheck : CircleDashed} size="md" />
                <Text weight="medium">{step.label}</Text>
              </Row>
              {step.done ? <Badge tone="success">Done</Badge> : <Button id={`btnSetup${step.key}`} size="sm" variant={step.key === nextKey ? 'primary' : 'outline'} startIcon={<Icon as={Plus} size="xs" />} onClick={() => { void navigate(step.to) }}>{step.action}</Button>}
            </Row>
          ))}
        </Stack>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
