import { useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Select } from '@app/components/formControls'
import { Fact, FilterBar, Grid, Show, Stack } from '@app/components/layout'
import { Alert, PageSpinner, PrimaryCard } from '@app/components/ui'
import { formatInteger } from '@app/utilities/numberFormat'
import { useAIRulesPack } from '../../hooks/useAIRules'
import { AI_RULE_PORTAL_OPTIONS } from '../../utils/aiRuleUtils'

export interface AIRulesPackTabProps {
  pageTitle: string
}

/** The Rules Pack Preview section: the exact rules text the chat reads for a portal (or for every portal), read-only, with its size. A change of a rule shows here after the page refetches. */
export function AIRulesPackTab({ pageTitle }: AIRulesPackTabProps) {
  //#region States
  const [portalScope, setPortalScope] = useState<string | null>(null)
  //#endregion

  //#region Hooks
  const { data: pack, isLoading, isFetching, error } = useAIRulesPack({ portalScope: portalScope ?? undefined })
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <FilterBar>
        <Select id="filterPackPortal" label="Portal" placeholder="All Portals" searchable={false} value={portalScope} options={[...AI_RULE_PORTAL_OPTIONS]} onChange={setPortalScope} />
      </FilterBar>
      <Show when={error}>
        <Alert tone="danger" title={pageTitle}>{errorMessage(error)}</Alert>
      </Show>
      <Show when={isLoading || isFetching}>
        <PageSpinner />
      </Show>
      <Show when={pack && !isFetching}>
        <PrimaryCard id="cardRulesPackSummary" title="Rules Pack">
          <Stack gap={4}>
            <Grid cols={3}>
              <Fact id="txtPackRuleCount" label="Active Rules" value={formatInteger(pack?.ruleCount)} />
              <Fact id="txtPackTokenEstimate" label="Estimated Tokens" value={formatInteger(pack?.packTokenEstimate)} />
              <Fact id="txtPackConfigVersion" label="Configuration Version" value={formatInteger(pack?.configVersion)} />
            </Grid>
            <Fact id="txtPackText" label="Pack Text" value={pack?.packText} multiline />
            <Fact id="txtPackLegend" label="Legend" value={pack?.legendText} multiline />
          </Stack>
        </PrimaryCard>
      </Show>
    </Stack>
  )
  //#endregion
}
