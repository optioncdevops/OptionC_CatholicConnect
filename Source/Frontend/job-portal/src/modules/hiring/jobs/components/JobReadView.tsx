import { Fact, Grid, Heading, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, PrimaryCard, RichTextView, SecondaryCard, TertiaryCard } from '@app/components/ui'
import { toPascalCase } from '@app/utilities/valueConvert'
import type { JobView } from '../types/Job.types'
import { jobApplyFacts, jobDescriptionParts, jobOverviewFacts } from '../utils/jobUtils'

export interface JobReadViewProps {
  /** The prefix of the ids (`jobDetails`, `jobPreview`), so the view can sit on two pages without clashing ids. */
  idPrefix: string
  view: JobView
  /** `primary` on a page (the default); `secondary` inside a card of the page (the Preview step of the form), the parts one level deeper. */
  level?: 'primary' | 'secondary'
}

/**
 * A job as a seeker will read it, in four cards: Overview (the facts), Description (the rich-text parts that hold text), Requirements (skills, languages and
 * the stated requirements) and How To Apply (method, link, form parts, contact). Used by Job Details and the Preview step of the job form.
 */
export function JobReadView({ idPrefix, view, level = 'primary' }: JobReadViewProps) {
  //#region Render
  const prefix = toPascalCase(idPrefix)
  const SectionCard = level === 'primary' ? PrimaryCard : SecondaryCard
  const PartCard = level === 'primary' ? SecondaryCard : TertiaryCard
  return (
    <Stack gap={6}>
      <SectionCard id={`card${prefix}Overview`} title="Overview">
        <Grid cols={3}>
          {jobOverviewFacts(view).map((fact) => (
            <Fact key={fact.key} id={`txt${prefix}${toPascalCase(fact.key)}`} label={fact.label} value={fact.value} />
          ))}
        </Grid>
      </SectionCard>
      <SectionCard id={`card${prefix}Description`} title="Description">
        <Stack gap={4}>
          {jobDescriptionParts(view).map((part) => (
            <PartCard key={part.key} id={`card${prefix}${toPascalCase(part.key)}`} title={part.label}>
              <RichTextView id={`txt${prefix}${toPascalCase(part.key)}`} value={part.value} />
            </PartCard>
          ))}
        </Stack>
      </SectionCard>
      <SectionCard id={`card${prefix}Requirements`} title="Requirements">
        <Stack gap={4}>
          <Stack gap={2}>
            <Heading level={4}>Skills</Heading>
            <Show when={view.skills.length > 0} fallback={<Text tone="subtle">-</Text>}>
              <Row gap={2} wrap>{view.skills.map((skill) => <Badge key={skill.id} tone="primary">{skill.name}</Badge>)}</Row>
            </Show>
          </Stack>
          <Stack gap={2}>
            <Heading level={4}>Languages</Heading>
            <Show when={view.languages.length > 0} fallback={<Text tone="subtle">-</Text>}>
              <Row gap={2} wrap>{view.languages.map((language) => <Badge key={language} tone="neutral">{language}</Badge>)}</Row>
            </Show>
          </Stack>
          <Stack gap={2}>
            <Heading level={4}>Other Requirements</Heading>
            <Show when={view.requirements.length > 0} fallback={<Text tone="subtle">-</Text>}>
              <Stack gap={1}>
                {view.requirements.map((requirement, index) => (
                  <Text key={`${requirement}-${String(index)}`}>{`${String(index + 1)}. ${requirement}`}</Text>
                ))}
              </Stack>
            </Show>
          </Stack>
        </Stack>
      </SectionCard>
      <SectionCard id={`card${prefix}HowToApply`} title="How To Apply">
        <Grid cols={3}>
          {jobApplyFacts(view).map((fact) => (
            <Fact key={fact.key} id={`txt${prefix}${toPascalCase(fact.key)}`} label={fact.label} value={fact.value} />
          ))}
        </Grid>
      </SectionCard>
    </Stack>
  )
  //#endregion
}
