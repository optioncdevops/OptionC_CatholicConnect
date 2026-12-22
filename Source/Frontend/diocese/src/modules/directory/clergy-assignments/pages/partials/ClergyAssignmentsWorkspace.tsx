import { useState, type ReactNode } from 'react'
import { ArrowRightLeft, BookOpen, Building, Church, Globe, GraduationCap, House, Landmark, Plus, X } from '@app/components/icons/fontAwesome'
import { notify } from '@app/components/feedback'
import { PageHeader, Show, Stack } from '@app/components/layout'
import { Badge, Button, ConfirmDialog, Icon, Tabs, Tooltip } from '@app/components/ui'
import { intToText, toPascalCase } from '@app/utilities/valueConvert'
import { useEndAssignment, useTransferClergy } from '../../hooks/useClergyAssignments'
import type { AssignmentTabKey, ClergyAssignmentOverview, PostAssignment, PostTabKey, TransferSelection, TransferTabKey } from '../../types/ClergyAssignment.types'
import { ASSIGNMENT_TABS, DEFAULT_ASSIGNMENT_TAB, POST_TAB_CONFIG, isRefused, moveParish, tabCount, toTransferMoves, toTransferReview } from '../../utils/clergyAssignmentUtils'
import { validateClergyTransfer } from '../../validators/ClergyAssignment.validator'
import { ClergyRecordsTab } from './ClergyRecordsTab'
import { PostAssignmentModal } from './PostAssignmentModal'
import { PostAssignmentsTab } from './PostAssignmentsTab'
import { TransferReviewModal } from './TransferReviewModal'
import { TransferTab } from './TransferTab'

/** The icon of each tab. */
const TAB_ICONS: Record<AssignmentTabKey, ReactNode> = {
  parish: <Icon as={Church} />,
  cluster: <Icon as={House} />,
  institution: <Icon as={Building} />,
  study: <Icon as={GraduationCap} />,
  outside: <Icon as={Globe} />,
  office: <Icon as={Landmark} />,
  records: <Icon as={BookOpen} />,
}

const isTransferTab = (tab: AssignmentTabKey): tab is TransferTabKey => tab === 'parish' || tab === 'cluster'
const isPostTab = (tab: AssignmentTabKey): tab is PostTabKey => tab === 'institution' || tab === 'study' || tab === 'outside' || tab === 'office'

/** The dialog of the add or edit of an assignment: the assignment to change, or none for an add. */
interface AssignmentDialog {
  item?: PostAssignment
}

export interface ClergyAssignmentsWorkspaceProps {
  pageTitle: string
  overview: ClergyAssignmentOverview
}

/**
 * The title band with the actions of the open tab (Transfer on the Parish and Cluster tabs, the Add button on the four assignment tabs), the seven tabs and the table of
 * the open tab; it keeps the transfer choices while another tab is open, and owns the dialogs (review a transfer, add or edit an assignment, end an assignment).
 */
export function ClergyAssignmentsWorkspace({ pageTitle, overview }: ClergyAssignmentsWorkspaceProps) {
  //#region Hooks
  const transfer = useTransferClergy()
  const endAssignment = useEndAssignment()
  //#endregion

  //#region States
  const [tab, setTab] = useState<AssignmentTabKey>(DEFAULT_ASSIGNMENT_TAB)
  const [selection, setSelection] = useState<TransferSelection>(new Map())
  const [reviewing, setReviewing] = useState(false)
  const [dialog, setDialog] = useState<AssignmentDialog | null>(null)
  const [ending, setEnding] = useState<PostAssignment | null>(null)
  //#endregion

  //#region Functions
  const moves = toTransferMoves(selection)
  /** The count beside a tab name: a brand badge on the open tab, a neutral one on the others; none on Clergy Records. */
  const tabBadge = (data: ClergyAssignmentOverview, key: AssignmentTabKey, open: AssignmentTabKey): ReactNode => {
    const count = tabCount(data, key)
    return count === null ? undefined : <Badge tone={key === open ? 'primary' : 'neutral'}>{intToText(count)}</Badge>
  }
  const tabItems = ASSIGNMENT_TABS.map((item) => ({ key: item.key, id: `tab${toPascalCase(item.label)}`, label: item.label, icon: TAB_ICONS[item.key], badge: tabBadge(overview, item.key, tab) }))
  const endConfig = ending ? POST_TAB_CONFIG[ending.type] : undefined
  //#endregion

  //#region Handlers
  const handleTransferClick = () => {
    const problem = validateClergyTransfer(moves, (move) => moveParish(selection, move))
    if (problem) notify.error(pageTitle, problem)
    else setReviewing(true)
  }

  const handleConfirmTransfer = () => {
    transfer.mutate({ moves }, {
      onSuccess: (result) => {
        notify.result(pageTitle, result)
        if (!isRefused(result)) setSelection(new Map())
        setReviewing(false)
      },
      onError: (e) => { notify.failure(pageTitle, e); setReviewing(false) },
    })
  }

  const handleConfirmEnd = () => {
    if (!ending) return
    endAssignment.mutate(ending.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setEnding(null) },
      onError: (e) => { notify.failure(pageTitle, e); setEnding(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={pageTitle}
        actions={isTransferTab(tab) ? (
          <>
            <Show when={moves.length > 0}>
              <Button id="btnClearTransfers" variant="outline" startIcon={<Icon as={X} />} disabled={transfer.isPending} onClick={() => { setSelection(new Map()) }}>Clear Selection</Button>
            </Show>
            <Tooltip content={moves.length === 0 ? 'Choose a new parish or cluster in a row first' : `Review and send ${String(moves.length)} ${moves.length === 1 ? 'move' : 'moves'}`}>
              <Button id="btnTransferClergy" startIcon={<Icon as={ArrowRightLeft} />} disabled={moves.length === 0} loading={transfer.isPending} onClick={handleTransferClick}>{moves.length > 0 ? `Transfer (${String(moves.length)})` : 'Transfer'}</Button>
            </Tooltip>
          </>
        ) : isPostTab(tab) ? (
          <Button id="btnAddAssignment" startIcon={<Icon as={Plus} />} onClick={() => { setDialog({}) }}>{POST_TAB_CONFIG[tab].add}</Button>
        ) : undefined}
      />
      <Tabs id="navClergyAssignments" items={tabItems} value={tab} onChange={setTab} />
      {isTransferTab(tab) && (
        <TransferTab
          key={tab}
          kind={tab}
          rows={overview[tab]}
          parishOptions={overview.parishOptions}
          clusterOptions={overview.clusterOptions}
          roleOptions={overview.roleOptions}
          selection={selection}
          onSelectionChange={setSelection}
        />
      )}
      {isPostTab(tab) && <PostAssignmentsTab key={tab} type={tab} rows={overview[tab]} onEdit={(item) => { setDialog({ item }) }} onEnd={setEnding} />}
      {tab === 'records' && <ClergyRecordsTab rows={overview.records} />}
      {dialog && isPostTab(tab) && (
        <PostAssignmentModal type={tab} item={dialog.item} people={overview.people} parishOptions={overview.parishOptions} pageTitle={pageTitle} onClose={() => { setDialog(null) }} />
      )}
      <TransferReviewModal open={reviewing} rows={toTransferReview(selection, [...overview.parish, ...overview.cluster])} loading={transfer.isPending} onConfirm={handleConfirmTransfer} onCancel={() => { setReviewing(false) }} />
      <ConfirmDialog
        id="dlgEndAssignment"
        open={ending !== null}
        tone="primary"
        title={endConfig?.endLabel ?? ''}
        recordName={ending ? `${ending.name}, ${ending.place}` : ''}
        message={ending?.type === 'study' ? 'Record the return today? The priest is then free for a new assignment.' : 'End this assignment today? It stays in the clergy record.'}
        loading={endAssignment.isPending}
        onConfirm={handleConfirmEnd}
        onCancel={() => { setEnding(null) }}
      />
    </Stack>
  )
  //#endregion
}
