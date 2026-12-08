import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Badge, PrimaryCard, SecondaryCard, TertiaryCard } from '@app/components/ui'
import type { SnapshotItemView, SnapshotView } from '../../utils/talentUtils'
import { TALENT_HINTS } from '../../validators/Talent.validator'

export interface TalentProfileViewProps {
  view: SnapshotView
}

/** One list of the profile (experience, education, certifications) as tertiary cards; nothing when the list is empty. */
function SnapshotList({ id, title, items }: { id: string; title: string; items: SnapshotItemView[] }) {
  //#region Render
  return (
    <Show when={items.length > 0}>
      <SecondaryCard id={id} title={title}>
        <Stack gap={3}>
          {items.map((item) => (
            <TertiaryCard key={item.key} id={`${id}${item.key}`} title={item.title} description={item.subtitle}>
              <Show when={item.description}>
                <Fact id={`txt${id}${item.key}Description`} label="Description" value={item.description} multiline />
              </Show>
            </TertiaryCard>
          ))}
        </Stack>
      </SecondaryCard>
    </Show>
  )
  //#endregion
}

/**
 * The live profile of a person in reach (PHASE.md JP7 D7-5): names, places, headline, about, experience, education, certifications, skills, languages and
 * the badges the person chose to show; never the e-mail. Every text is shown as plain text. **A copy of `ProfileSnapshotView` of `hiring/applicants`**
 * (a module never imports another, D7-18): a change to the profile view is made in every copy in the same change; this one differs only in its ids,
 * its description and the missing e-mail fact.
 */
export function TalentProfileView({ view }: TalentProfileViewProps) {
  //#region Render
  return (
    <PrimaryCard id="cardTalentProfile" title="Profile" description={TALENT_HINTS.profile}>
      <Stack gap={4}>
        <Grid cols={3}>
          {view.facts.map((fact) => <Fact key={fact.key} id={`txtTalentProfile${fact.key}`} label={fact.label} value={fact.value} />)}
        </Grid>
        <Show when={view.about}>
          <Fact id="txtTalentProfileAbout" label="About" value={view.about} multiline />
        </Show>
        <SnapshotList id="cardTalentExperience" title="Experience" items={view.experiences} />
        <SnapshotList id="cardTalentEducation" title="Education" items={view.education} />
        <SnapshotList id="cardTalentCertifications" title="Certifications" items={view.certifications} />
        <Grid cols={2}>
          <Fact id="txtTalentProfileSkills" label="Skills" value={view.skills} />
          <Fact id="txtTalentProfileLanguages" label="Languages" value={view.languages} />
        </Grid>
        <Show when={view.badges.length > 0}>
          <Stack gap={2}>
            <Text tone="muted" size="xs" weight="medium">Badges</Text>
            <Row gap={2} wrap>
              {view.badges.map((badge) => <Badge key={badge} tone="gold">{badge}</Badge>)}
            </Row>
          </Stack>
        </Show>
      </Stack>
    </PrimaryCard>
  )
  //#endregion
}
