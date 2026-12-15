import { useState } from 'react'
import { BookOpen, ChevronDown } from '@app/components/icons/fontAwesome'
import { Fact, Grid, Show, Stack } from '@app/components/layout'
import { Badge, Button, Icon, PrimaryCard, SecondaryCard } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import { STAGE_GUIDE, STAGE_ID, stageTone } from '../../utils/formationUtils'

/** The Stage Guide (URD Section 5): purpose, usual length, milestones and what is needed to move on, for each stage; closed until asked for. */
export function StageGuideCard({ showMinor }: { showMinor: boolean }) {
  //#region States
  const [open, setOpen] = useState(false)
  //#endregion

  //#region Render
  return (
    <PrimaryCard
      id="cardStageGuide"
      title="Stage Guide"
      description="The four stages of the Program of Priestly Formation (6th edition)."
      actions={<Button id="btnToggleStageGuide" variant="outline" size="sm" startIcon={<Icon as={open ? ChevronDown : BookOpen} />} onClick={() => { setOpen((value) => !value) }}>{open ? 'Hide' : 'Show'}</Button>}
    >
      <Show when={open}>
        <Grid cols={showMinor ? 'cards-3' : 4}>
          {STAGE_GUIDE.filter((entry) => showMinor || entry.stageId !== STAGE_ID.minorPathway).map((entry, index) => (
            <SecondaryCard key={entry.stage} id={`cardGuide${toPascalCase(entry.stage)}`} title={`${String(index + 1)}. ${entry.stage}`} actions={<Badge tone={stageTone(entry.stageId)}>{entry.length}</Badge>}>
              <Stack gap={2}>
                <Fact label="Purpose" value={entry.purpose} />
                <Fact label="Milestones In This Stage" value={entry.milestones} />
                <Fact label="To Move On" value={entry.toMoveOn} />
              </Stack>
            </SecondaryCard>
          ))}
        </Grid>
      </Show>
    </PrimaryCard>
  )
  //#endregion
}
