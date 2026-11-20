import { Building2, Church, Home, Landmark, Network, School, UserRound, Users, UsersRound } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, StatCard, Text, WelcomeBanner } from '@app/components/layout'
import { Alert, Avatar, Button, PrimaryCard, Icon, PageSpinner } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { intToText } from '@app/utilities/valueConvert'
import { useDashboard } from '../hooks/useDashboard'
import { cardDates, DASHBOARD_MINISTRY_KIND, DASHBOARD_PATHS, dashboardTiles, ministriesOfKind, parishAddress, parishFacts } from '../utils/dashboardUtils'
import { DashboardBannerTile } from './partials/DashboardBannerTile'
import { DashboardListCard } from './partials/DashboardListCard'

const PAGE_TITLE = 'Dashboard'

/** The icon of each figure, by the menu feature it counts. */
const TILE_ICONS: Readonly<Record<number, AppIconComponent>> = { 34: Church, 5: Home, 6: Users, 40: Landmark, 42: UsersRound, 43: Network, 100: School }

/**
 * The dashboard of the Parish app (legacy `dashboard`, P76): the parish header with its logo and pastor, a figure per page the role may read, the banners,
 * the latest announcements, the current connect cards, the councils and associations with their members and the institutions. The server sends only the
 * sections the role may read; the saint of the day and the gospel are deferred (P9).
 */
export default function DashboardPage() {
  //#region Hooks
  const navigate = useNavigate()
  const dashboard = useDashboard()
  //#endregion

  //#region Handlers
  const openProfile = () => { void navigate('/profile') }
  //#endregion

  //#region Render
  if (dashboard.isLoading) return <PageSpinner />
  if (dashboard.error || !dashboard.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(dashboard.error)}</Alert>

  const { parish, access, tiles, banners, announcements, connectCards, ministries, institutions } = dashboard.data
  const figures = dashboardTiles(tiles)

  return (
    <Stack gap={6}>
      <PageHeader
        id="txtPageTitle"
        title={PAGE_TITLE}
        actions={<Button id="btnMyProfile" variant="outline" startIcon={<Icon as={UserRound} />} onClick={openProfile}>My Profile</Button>}
      />
      <WelcomeBanner description="Here's what's happening across your parish." />
      <PrimaryCard title="Parish Details">
        <Stack gap={4}>
          <Row gap={4}>
            <Avatar name={parish.parishName} src={toImageDataUrl(parish.logo, parish.logoContentType)} size="lg" />
            <Stack gap={0}>
              <Text id="txtDashboardParishName" size="lg" weight="semibold">{parish.parishName}</Text>
              <Text id="txtDashboardAddress" tone="muted">{parishAddress(parish)}</Text>
            </Stack>
          </Row>
          <Grid cols={4}>
            {parishFacts(parish).map((fact) => <Fact key={fact.id} id={fact.id} label={fact.label} value={fact.value} />)}
          </Grid>
          <Grid cols={4}>
            <Fact id="txtDashboardPastor" label="Parish Pastor" value={parish.pastorName ?? undefined} />
            <Fact id="txtDashboardPastorEmail" label="Pastor Email" value={parish.pastorEmail ?? undefined} />
            <Fact id="txtDashboardPastorPhone" label="Pastor Phone" value={parish.pastorMobile ?? undefined} />
          </Grid>
        </Stack>
      </PrimaryCard>
      <Show when={figures.length > 0}>
        <Grid cols={4}>
          {figures.map((figure) => (
            <StatCard key={figure.featureId} label={figure.label} value={intToText(figure.total)} icon={<Icon as={TILE_ICONS[figure.featureId] ?? Building2} />} />
          ))}
        </Grid>
      </Show>
      <Show when={banners.length > 0}>
        <Grid cols={3}>
          {banners.map((banner) => <DashboardBannerTile key={banner.id} banner={banner} />)}
        </Grid>
      </Show>
      <Grid cols={2}>
        <Show when={access.canReadAnnouncements}>
          <DashboardListCard
            id="cardDashboardAnnouncements"
            title="Announcements"
            emptyTitle="No Current Announcements"
            viewAllPath={DASHBOARD_PATHS.announcements}
            items={announcements.map((item) => ({ id: intToText(item.id), primary: item.title, secondary: formatDate(item.dateFrom) }))}
          />
        </Show>
        <Show when={access.canReadConnectCards}>
          <DashboardListCard
            id="cardDashboardConnectCards"
            title="Connect Cards"
            emptyTitle="No Current Connect Cards"
            viewAllPath={DASHBOARD_PATHS.connectCards}
            items={connectCards.map((card) => ({ id: intToText(card.id), primary: card.name, secondary: cardDates(card.dateFrom, card.dateTo) }))}
          />
        </Show>
        <Show when={access.canReadCouncils}>
          <DashboardListCard
            id="cardDashboardCouncils"
            title="Councils"
            emptyTitle="No Councils"
            viewAllPath={DASHBOARD_PATHS.councils}
            items={ministriesOfKind(ministries, DASHBOARD_MINISTRY_KIND.council).map((item) => ({ id: intToText(item.id), primary: item.name, badge: `${intToText(item.memberCount)} Members` }))}
          />
        </Show>
        <Show when={access.canReadAssociations}>
          <DashboardListCard
            id="cardDashboardAssociations"
            title="Groups And Associations"
            emptyTitle="No Associations"
            viewAllPath={DASHBOARD_PATHS.associations}
            items={ministriesOfKind(ministries, DASHBOARD_MINISTRY_KIND.association).map((item) => ({ id: intToText(item.id), primary: item.name, badge: `${intToText(item.memberCount)} Members` }))}
          />
        </Show>
        <Show when={access.canReadInstitutions}>
          <DashboardListCard
            id="cardDashboardInstitutions"
            title="Institutions"
            emptyTitle="No Institutions"
            viewAllPath={DASHBOARD_PATHS.institutions}
            items={institutions.map((item) => ({ id: intToText(item.id), primary: item.name, secondary: `Established On ${formatDate(item.establishedOn)}` }))}
          />
        </Show>
      </Grid>
    </Stack>
  )
  //#endregion
}
