import { Users } from '@app/components/icons/fontAwesome'
import { PortalCard } from '@app/components/portal'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, EmptyState, Skeleton, TertiaryCard, Icon } from '@app/components/ui'
import { intToText } from '@app/utilities/valueConvert'
import { useRosaryGatherings } from '../../hooks/useRosary'

interface RosaryGatheringsCardProps {
  pageTitle: string
}

/** The Pray With The Parish card: the rosary gatherings of the parish with the day and time and a tag. */
export function RosaryGatheringsCard({ pageTitle }: RosaryGatheringsCardProps) {
  //#region Hooks
  const gatherings = useRosaryGatherings()
  //#endregion

  //#region Render
  const items = gatherings.data ?? []
  return (
    <PortalCard id="cardRosaryGatherings" icon={<Icon as={Users} size="md" />} title="Pray With The Parish">
      <Stack gap={3}>
        <Show when={gatherings.error}>
          <Alert tone="danger" title={pageTitle}>{errorMessage(gatherings.error)}</Alert>
        </Show>
        <Show when={gatherings.isLoading}>
          <Skeleton height="lg" />
        </Show>
        <Show when={!gatherings.isLoading && !gatherings.error && items.length === 0}>
          <EmptyState compact title="No Gatherings Yet" description="The parish has not added a rosary gathering." />
        </Show>
        <Show when={items.length > 0}>
          <Stack gap={2}>
            {items.map((item) => (
              <TertiaryCard key={item.id} id={`cardRosaryGathering${intToText(item.id)}`}>
                <Row justify="between" align="center" gap={2} wrap>
                  <Stack gap={0}>
                    <Text weight="semibold">{item.title}</Text>
                    <Show when={item.whenText !== ''}>
                      <Text size="xs" tone="muted">{item.whenText}</Text>
                    </Show>
                  </Stack>
                  <Show when={item.tag !== ''}>
                    <Badge tone="primary">{item.tag}</Badge>
                  </Show>
                </Row>
              </TertiaryCard>
            ))}
          </Stack>
        </Show>
      </Stack>
    </PortalCard>
  )
  //#endregion
}
