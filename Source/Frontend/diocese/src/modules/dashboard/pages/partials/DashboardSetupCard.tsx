import { CircleCheck, CircleDashed } from 'lucide-react'
import { Row, Stack, Text } from '@app/components/layout'
import { Badge, Icon, PrimaryCard, ProgressRing, TextLink } from '@app/components/ui'
import type { DashboardSetupStep } from '../../types/Dashboard.types'

export interface DashboardSetupCardProps {
  steps: DashboardSetupStep[]
}

/** The "Set Up Your Diocese" card: one row per step with its state and a link to add the first record. Shown only while a step is open. */
export function DashboardSetupCard({ steps }: DashboardSetupCardProps) {
  //#region Render
  const done = steps.filter((step) => step.done).length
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
              {step.done ? <Badge tone="success">Done</Badge> : <TextLink id={`lnkSetup${step.key}`} to={step.to}>{step.action}</TextLink>}
            </Row>
          ))}
        </Stack>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
