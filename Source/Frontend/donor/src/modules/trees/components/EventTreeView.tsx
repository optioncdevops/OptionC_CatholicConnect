import { useState } from 'react'
import { Network } from 'lucide-react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { NativeSelect } from '@app/components/form'
import { FilterBar, Show, Stack, Text } from '@app/components/layout'
import { Alert, EmptyState, Icon, PrimaryCard, Skeleton } from '@app/components/ui'
import { formatMoney } from '@app/utilities/money'
import { useEventTree, useTreeEvents } from '../hooks/useTrees'
import type { TreeKind } from '../types/Tree.types'
import { buildTree, chosenEventId, treeEventOptions } from '../utils/treeUtils'
import { isEventChosen } from '../validators/Tree.validator'
import { TreeBranchView } from './TreeBranchView'

interface EventTreeViewProps {
  kind: TreeKind
  pageTitle: string
}

/** The event picker and the tree of the chosen event (the event total, then each person with his amount and the people below him). */
export function EventTreeView({ kind, pageTitle }: EventTreeViewProps) {
  //#region States
  const [event, setEvent] = useState('')
  const events = useTreeEvents(kind)
  const tree = useEventTree(kind, chosenEventId(event))
  const branches = buildTree(tree.data?.nodes ?? [])
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <FilterBar>
        <NativeSelect id="ddlTreeEvent" label="Events" placeholder="Select event" options={treeEventOptions(events.data ?? [])} value={event} onChange={(e) => { setEvent(e.target.value) }} />
      </FilterBar>
      <Show when={events.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(events.error)}</Alert>
      </Show>
      <Show when={tree.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(tree.error)}</Alert>
      </Show>
      <Show when={isEventChosen(event) && tree.isLoading}>
        <Skeleton height="lg" />
      </Show>
      <Show when={tree.data}>
        <PrimaryCard id="cardEventTree" title={tree.data?.eventName} actions={<Text id="txtTreeRaised" weight="semibold">{`Raised Amount: ${formatMoney(tree.data?.raisedAmount)}`}</Text>}>
          <Show when={branches.length > 0} fallback={<EmptyState icon={<Icon as={Network} size="lg" />} title="No Data Available" />}>
            <Stack gap={4}>
              {branches.map((branch) => <TreeBranchView key={branch.node.nodeId} branch={branch} />)}
            </Stack>
          </Show>
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
