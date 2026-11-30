import { useNavigate } from 'react-router-dom'
import { ArrowRight, CheckCircle2, Repeat } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { PageHeader, Row, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PrimaryCard, TertiaryCard } from '@app/components/ui'
import { useSession } from '@app/stores/sessionStore'
import { useGuideViewAs } from '../hooks/usePrototypeGuide'
import type { GuideStep } from '../types/PrototypeGuide.types'
import { GUIDE_SCENARIOS, QA_ITEMS } from '../utils/prototypeGuideUtils'

const PAGE_TITLE = 'Prototype Guide'

/**
 * Prototype only: the demo scenarios step by step, each with the person to view the portal as and the page to open (View As And Open does both), and the
 * final QA checklist. The data resets on reload, so a scenario is walked in one visit.
 */
export default function PrototypeGuidePage() {
  //#region Hooks
  const navigate = useNavigate()
  const userId = useSession((state) => state.user?.id)
  const viewAs = useGuideViewAs()
  //#endregion

  //#region Handlers
  const handleOpen = (step: GuideStep) => {
    if (step.accountKey === userId) {
      void navigate(step.path)
      return
    }
    viewAs.mutate(step.accountKey, {
      onSuccess: (result) => { notify.result('View As', result); void navigate(step.path) },
      onError: (e) => { notify.failure(PAGE_TITLE, e) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={5}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} actions={<Badge tone="gold">Prototype</Badge>} />
      <Alert tone="info" title="How To Use It">Each step names the person to view the portal as and the page to open. View As And Open switches the person (as the View As menu does) and opens the page. Changes reset when the page is reloaded.</Alert>
      {GUIDE_SCENARIOS.map((scenario) => (
        <PrimaryCard key={scenario.key} id={`cardScenario${scenario.key}`} title={scenario.title} description={scenario.phases}>
          <Stack gap={3}>
            {scenario.steps.map((step, index) => (
              <TertiaryCard key={step.key} id={`cardStep${step.key}`}>
                <Row justify="between" gap={3} wrap>
                  <Stack gap={1}>
                    <Row gap={2} wrap>
                      <Badge tone="primary">Step {index + 1}</Badge>
                      <Text weight="semibold">{step.person}</Text>
                      <Text tone="muted">· {step.page}</Text>
                    </Row>
                    <Text>{step.action}</Text>
                  </Stack>
                  <Button
                    id={`btnOpenStep${step.key}`}
                    size="sm"
                    variant={step.accountKey === userId ? 'outline' : 'primary'}
                    startIcon={<Icon as={step.accountKey === userId ? ArrowRight : Repeat} />}
                    loading={viewAs.isPending && viewAs.variables === step.accountKey}
                    onClick={() => { handleOpen(step) }}
                  >
                    {step.accountKey === userId ? 'Open Page' : 'View As And Open'}
                  </Button>
                </Row>
              </TertiaryCard>
            ))}
          </Stack>
        </PrimaryCard>
      ))}
      <PrimaryCard id="cardFinalQa" title="Final QA Checklist" description="What the prototype must show before it is handed over.">
        <Stack gap={2}>
          {QA_ITEMS.map((item) => (
            <Row key={item} gap={2} align="start">
              <Icon as={CheckCircle2} />
              <Text>{item}</Text>
            </Row>
          ))}
        </Stack>
      </PrimaryCard>
    </Stack>
  )
  //#endregion
}
