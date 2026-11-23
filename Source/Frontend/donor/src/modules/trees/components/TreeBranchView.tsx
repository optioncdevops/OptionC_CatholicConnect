import { CornerDownRight, UserRound } from 'lucide-react'
import { Row, Stack, Text } from '@app/components/layout'
import { Icon } from '@app/components/ui'
import { formatMoney } from '@app/utilities/money'
import { idToText } from '@app/utilities/valueConvert'
import type { TreeBranch } from '../types/Tree.types'

/** One person of a tree with his amount, and the people below him drawn under an indent arrow (a tree is at most 6 rows deep). */
export function TreeBranchView({ branch }: { branch: TreeBranch }) {
  //#region Functions
  const key = idToText(branch.node.nodeId)
  //#endregion

  //#region Render
  return (
    <Stack gap={2}>
      <Row gap={2}>
        <Icon as={UserRound} />
        <Text id={`txtTreeNodeName${key}`} weight="semibold">{branch.node.name || '-'}</Text>
        <Text id={`txtTreeNodeAmount${key}`} tone="muted">{formatMoney(branch.node.amount)}</Text>
      </Row>
      {branch.children.length > 0 && (
        <Row gap={2} align="start">
          <Icon as={CornerDownRight} />
          <Stack gap={2}>
            {branch.children.map((child) => <TreeBranchView key={child.node.nodeId} branch={child} />)}
          </Stack>
        </Row>
      )}
    </Stack>
  )
  //#endregion
}
