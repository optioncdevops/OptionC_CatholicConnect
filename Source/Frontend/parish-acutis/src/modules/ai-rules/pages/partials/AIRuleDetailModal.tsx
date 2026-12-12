import { X } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Alert, Badge, Button, Icon, Modal, PageSpinner } from '@app/components/ui'
import { formatUtcDateTime } from '@app/utilities/dateFormat'
import { useAIRule } from '../../hooks/useAIRules'
import { AI_RULE_EFFECT_TONES, aiRuleAppliesToText, aiRuleCategoryLabel, aiRuleEffectLabel, aiRulePortalLabel } from '../../utils/aiRuleUtils'

export interface AIRuleDetailModalProps {
  /** The rule to show. */
  id: number
  pageTitle: string
  onClose: () => void
}

/** "Rule Details": the read-only view of one rule with the messages the user sees. A locked rule is explained: it is part of the baseline and cannot be edited or switched off here. */
export function AIRuleDetailModal({ id, pageTitle, onClose }: AIRuleDetailModalProps) {
  //#region Hooks
  const { data: rule, isLoading, error } = useAIRule(id)
  //#endregion

  //#region Render
  return (
    <Modal
      id="dlgAIRuleDetail"
      open
      onClose={onClose}
      title="Rule Details"
      description={rule?.code}
      size="lg"
      footer={<Button startIcon={<Icon as={X} />} id="btnCloseAIRuleDetail" variant="outline" onClick={onClose}>Close</Button>}
    >
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading}>
        <PageSpinner />
      </Show>
      <Show when={rule}>
        <Stack gap={4}>
          <Show when={rule?.isLocked}>
            <Alert tone="info" title="Locked Rule">This rule is part of the locked baseline. It can be read here but it cannot be edited, switched off or deleted from this screen.</Alert>
          </Show>
          <Grid cols={2}>
            <Fact id="txtRuleDetailCode" label="Code" value={rule?.code} />
            <Fact id="txtRuleDetailCategory" label="Category" value={rule ? aiRuleCategoryLabel(rule.category) : undefined} />
            <Fact id="txtRuleDetailEffect" label="Effect" value={rule ? <Badge tone={AI_RULE_EFFECT_TONES[rule.effect] ?? 'neutral'}>{aiRuleEffectLabel(rule.effect)}</Badge> : undefined} />
            <Fact id="txtRuleDetailSubject" label="Subject" value={rule?.subject} />
            <Fact id="txtRuleDetailPortal" label="Portal" value={rule ? aiRulePortalLabel(rule.portalScope) : undefined} />
            <Fact id="txtRuleDetailAppliesTo" label="Applies To" value={rule ? aiRuleAppliesToText(rule) : undefined} />
            <Fact id="txtRuleDetailStatus" label="Status" value={rule ? <Badge tone={rule.isActive ? 'success' : 'neutral'} dot>{rule.isActive ? 'Active' : 'Inactive'}</Badge> : undefined} />
            <Fact id="txtRuleDetailVersion" label="Version" value={rule?.version} />
            <Fact id="txtRuleDetailSpanishReviewed" label="Spanish Reviewed" value={rule ? (rule.isSpanishReviewed ? 'Yes' : 'No') : undefined} />
            <Fact id="txtRuleDetailUpdated" label="Updated" value={formatUtcDateTime(rule?.updatedAt)} />
            <Fact id="txtRuleDetailCreated" label="Created" value={formatUtcDateTime(rule?.createdAt)} />
          </Grid>
          <Fact id="txtRuleDetailInstruction" label="Instruction" value={rule?.instructionEn} multiline />
          <Fact id="txtRuleDetailMessageEn" label="Message (English)" value={rule?.messageEn} multiline />
          <Fact id="txtRuleDetailMessageEs" label="Message (Spanish)" value={rule?.messageEs} multiline />
        </Stack>
      </Show>
    </Modal>
  )
  //#endregion
}
