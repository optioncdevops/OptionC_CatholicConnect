import { ArrowLeft, Pencil } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Badge, Button, Icon, PageSpinner, SecondaryCard } from '@app/components/ui'
import { useFeatureAccess } from '@app/hooks/useFeatureAccess'
import { formatDateTime } from '@app/utilities/dateFormat'
import { joinFilled } from '@app/utilities/valueConvert'
import { NewsletterCoverTile } from '../components/NewsletterCoverTile'
import { NewsletterOpenButton } from '../components/NewsletterOpenButton'
import { useNewsletterItem } from '../hooks/useNewsletter'
import { NEWSLETTERS_PATH, issueFileOf, newsletterIdFromState, newsletterIssueText, newsletterStatusName, newsletterStatusTone } from '../utils/newsletterUtils'

const PAGE_TITLE = 'Newsletter'

/**
 * One newsletter read only (`/view-newsletter`, the id in `location.state`): the cover, the title, the publication, the issue period and date, the short description
 * and Open (the issue file saved through the API, or the external link in a new tab), then the publishing window and the audience (parishes and roles). Edit only
 * where the API says `isEditable`.
 */
export default function NewsletterViewPage() {
  //#region Hooks
  const navigate = useNavigate()
  const { state } = useLocation()
  const id = newsletterIdFromState(state)
  const access = useFeatureAccess(NEWSLETTERS_PATH)
  const newsletter = useNewsletterItem(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to={NEWSLETTERS_PATH} replace />
  if (newsletter.isLoading) return <PageSpinner />
  if (newsletter.error || !newsletter.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(newsletter.error)}</Alert>
  const { item, parishes, roles, files } = newsletter.data

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={
          <Row gap={2}>
            <Show when={access.canWrite && item.isEditable}>
              <Button id="btnEditNewsletter" startIcon={<Icon as={Pencil} />} onClick={() => { void navigate('/edit-newsletter', { state: { id: item.id } }) }}>Edit</Button>
            </Show>
            <Button id="btnBackToNewsletters" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate(NEWSLETTERS_PATH) }}>Back</Button>
          </Row>
        }
      />
      <PagePanel>
        <Grid cols={item.hasCover ? '2-1' : 1}>
          <SecondaryCard id="sectionNewsletterView" title={item.title} description={newsletterIssueText(item.issuePeriod, item.issueDate)}>
            <Stack gap={4}>
              <Row gap={2} wrap>
                <Badge tone="primary">{item.publicationName}</Badge>
                <Show when={item.isCurrent}><Badge tone="success">Current</Badge></Show>
                <Show when={item.isFeatured}><Badge tone="gold">Featured</Badge></Show>
                <Show when={item.isEditable}><Badge tone={newsletterStatusTone(item.status)} dot>{newsletterStatusName(item.status)}</Badge></Show>
              </Row>
              <Show when={item.shortDescription}>
                <Text id="txtNewsletterShortDescription" size="md" breakWords>{item.shortDescription}</Text>
              </Show>
              <Row gap={2} wrap>
                <NewsletterOpenButton
                  id="btnOpenNewsletter"
                  newsletterId={item.id}
                  title={item.title}
                  fileName={issueFileOf(files)?.originalName}
                  sourceType={item.sourceType}
                  hasFile={item.hasFile}
                  externalUrl={item.externalUrl}
                  pageTitle={PAGE_TITLE}
                />
              </Row>
            </Stack>
          </SecondaryCard>
          <Show when={item.hasCover}>
            <NewsletterCoverTile newsletterId={item.id} name={item.coverOriginalName ?? item.title} />
          </Show>
        </Grid>
        <SecondaryCard id="sectionNewsletterAudienceView" title="Publishing And Audience">
          <Grid cols={2}>
            <Fact id="txtNewsletterPublishAt" label="Publish At" value={formatDateTime(item.publishAt)} />
            <Fact id="txtNewsletterExpiresAt" label="Expires At" value={formatDateTime(item.expiresAt)} />
            <Fact id="txtNewsletterParishes" label="Parishes" value={item.allParishes ? 'All Parishes' : joinFilled(parishes.map((parish) => parish.name))} />
            <Fact id="txtNewsletterRoles" label="Roles" value={roles.length === 0 ? 'Every Role' : joinFilled(roles.map((role) => role.name))} />
          </Grid>
        </SecondaryCard>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
