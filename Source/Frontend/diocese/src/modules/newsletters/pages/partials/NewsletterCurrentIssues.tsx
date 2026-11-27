import { Eye } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { Grid, Row, Show, Stack } from '@app/components/layout'
import { Badge, Button, Icon, PrimaryCard, SecondaryCard, Skeleton } from '@app/components/ui'
import { NewsletterCoverTile } from '../../components/NewsletterCoverTile'
import { useCurrentNewsletters } from '../../hooks/useNewsletter'
import { newsletterIssueText } from '../../utils/newsletterUtils'

export interface NewsletterCurrentIssuesProps {
  /** Shows the "Diocese" badge on a diocese issue (the Parish portal). */
  showSource: boolean
}

/**
 * Current Issues: the published current issue of each publication (cover, title, publication, period and date, View) above the archive. Hidden when no publication
 * has a current issue and when the call fails (the archive below reads the same endpoint and shows the error once); the cards show skeletons while loading.
 */
export function NewsletterCurrentIssues({ showSource }: NewsletterCurrentIssuesProps) {
  //#region Hooks
  const navigate = useNavigate()
  const { data, isLoading, error } = useCurrentNewsletters()
  //#endregion

  //#region Render
  if (error) return null
  if (isLoading) {
    return (
      <PrimaryCard id="sectionNewsletterCurrentIssues" title="Current Issues">
        <Grid cols={4}>
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Grid>
      </PrimaryCard>
    )
  }
  const items = data?.items ?? []
  if (items.length === 0) return null
  return (
    <PrimaryCard id="sectionNewsletterCurrentIssues" title="Current Issues">
      <Grid cols={4}>
        {items.map((issue) => (
          <SecondaryCard
            key={issue.id}
            id={`sectionCurrentNewsletter${String(issue.id)}`}
            title={issue.title}
            description={newsletterIssueText(issue.issuePeriod, issue.issueDate)}
            footer={
              <Button
                id={`btnViewCurrentNewsletter${String(issue.id)}`}
                variant="outline"
                size="sm"
                startIcon={<Icon as={Eye} />}
                aria-label={`View ${issue.title}`}
                onClick={() => { void navigate('/view-newsletter', { state: { id: issue.id } }) }}
              >
                View
              </Button>
            }
          >
            <Stack gap={3}>
              <Show when={issue.hasCover}>
                <NewsletterCoverTile newsletterId={issue.id} name={issue.title} aspect="square" />
              </Show>
              <Row gap={2} wrap>
                <Badge tone="primary">{issue.publicationName}</Badge>
                <Show when={showSource && issue.isDiocese}><Badge tone="info">Diocese</Badge></Show>
              </Row>
            </Stack>
          </SecondaryCard>
        ))}
      </Grid>
    </PrimaryCard>
  )
  //#endregion
}
