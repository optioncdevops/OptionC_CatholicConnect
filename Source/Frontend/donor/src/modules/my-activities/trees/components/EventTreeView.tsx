import { useState } from 'react'
import { DollarSign, HandCoins, Layers, Network, Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/formControls'
import { Grid, Show, Stack, StatCard, MetricBar } from '@app/components/layout'
import { Alert, EmptyState, Icon, SecondaryCard, Skeleton, TreeView, TreeViewActions, useTreeView } from '@app/components/ui'
import { formatMoney } from '@app/utilities/money'
import { useEventTree, useTreeEvents } from '../hooks/useTrees'
import type { TreeKind } from '../types/Tree.types'
import { buildTree, chosenEventId, toTreeViewItems, treeEventOptions, treeSummary } from '../utils/treeUtils'
import { isEventChosen } from '../validators/Tree.validator'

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
  const summary = treeSummary(branches)
  const items = toTreeViewItems(branches)
  const treeState = useTreeView(items)
  const noEvents = events.isSuccess && events.data.length === 0
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      {/* The event picker and the figures of its tree share one row (owner, 2026-11-25). */}
      <Grid cols="picker-kpi" align="center">
        <Select id="ddlTreeEvent" label="Events" placeholder="Select event" options={treeEventOptions(events.data ?? [])} value={event} onChange={(value) => { setEvent(value ?? '') }} />
        <Show when={tree.data}>
          <MetricBar>
            <StatCard id="txtTreeRaised" label="Raised Amount" value={formatMoney(tree.data?.raisedAmount)} hint={tree.data?.eventName} icon={<Icon as={DollarSign} />} />
            <StatCard id="txtTreePeople" label="People In Tree" value={String(summary.people)} icon={<Icon as={Users} />} tone="info" muted={summary.people === 0} />
            <StatCard id="txtTreeGivers" label="Givers" value={String(summary.givers)} icon={<Icon as={HandCoins} />} tone="warning" muted={summary.givers === 0} />
            <StatCard id="txtTreeLevels" label="Levels" value={String(summary.levels)} icon={<Icon as={Layers} />} tone="danger" muted={summary.levels === 0} />
          </MetricBar>
        </Show>
      </Grid>
      <Show when={events.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(events.error)}</Alert>
      </Show>
      <Show when={tree.error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(tree.error)}</Alert>
      </Show>
      {/* The tree card is always on the page (owner, 2026-11-25: no blank area): it asks for an event, shows a placeholder while the tree loads, then the tree. */}
      <SecondaryCard id="cardEventTree" title={tree.data?.eventName ?? 'Tree'} actions={tree.data ? <TreeViewActions id="treeEvent" state={treeState} /> : undefined}>
        <Show when={isEventChosen(event)} fallback={<EmptyState icon={<Icon as={Network} size="lg" />} title={noEvents ? 'No Events Found' : 'Select An Event'} description={noEvents ? 'There is no event to show a tree for yet.' : 'Choose an event above to see its tree.'} />}>
          <Show when={!tree.isLoading} fallback={<Skeleton height="lg" />}>
            <Show when={branches.length > 0} fallback={<EmptyState icon={<Icon as={Network} size="lg" />} title="No Data Available" />}>
              <TreeView id="treeEvent" label={tree.data?.eventName ?? 'Tree'} items={items} state={treeState} />
            </Show>
          </Show>
        </Show>
      </SecondaryCard>
    </Stack>
  )
  //#endregion
}
