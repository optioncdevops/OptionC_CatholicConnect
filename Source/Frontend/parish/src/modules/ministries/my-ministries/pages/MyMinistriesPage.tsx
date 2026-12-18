import { Users } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, PagePanel, Show, Stack } from '@app/components/layout'
import { Alert, EmptyState, Icon, PageSpinner } from '@app/components/ui'
import { useMyMinistries } from '../hooks/useMyMinistries'
import { MyMinistryCardView } from './partials/MyMinistryCardView'

const PAGE_TITLE = 'My Ministries'

/**
 * The Groups page (`/ministry-groups`, menu feature 102; legacy `minitries-groups`): a card for each council, association and community of the parish in
 * which the signed-in user is an active member. The list comes from the token's user; nothing is sent.
 */
export default function MyMinistriesPage() {
  //#region Hooks
  const cards = useMyMinistries()
  //#endregion

  //#region Render
  if (cards.isLoading) return <PageSpinner />
  if (cards.error || !cards.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(cards.error)}</Alert>

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <PagePanel>
      <Show when={cards.data.length === 0}>
        <EmptyState icon={<Icon as={Users} size="lg" />} title="No Ministries Yet" description="You are not an active member of any council, association or community." />
      </Show>
      <Show when={cards.data.length > 0}>
        <Grid cols={3}>
          {cards.data.map((card) => <MyMinistryCardView key={card.id} card={card} />)}
        </Grid>
      </Show>
      </PagePanel>
    </Stack>
  )
  //#endregion
}
