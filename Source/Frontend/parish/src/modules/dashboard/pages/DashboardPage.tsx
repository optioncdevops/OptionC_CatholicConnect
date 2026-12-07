import { Building2, Church, Home, Landmark, Network, School, UserRound, Users, UsersRound } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations'
import { Alert, Avatar, Button, Icon, PageSpinner } from '@app/components/ui'
import { Card, CardCell, CardGrid, CardLink, KpiCard, PageToolbar } from '@app/components/workspace'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { formatDate, formatLongDate, todayIsoDate } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { intToText } from '@app/utilities/valueConvert'
import { useDashboard } from '../hooks/useDashboard'
import { useDashboardInstitutionsCard } from '../hooks/useDashboardInstitutionsCard'
import { cardDates, DASHBOARD_MINISTRY_KIND, DASHBOARD_PATHS, dashboardTiles, formatCount, ministriesOfKind, parishAddress, parishFacts } from '../utils/dashboardUtils'
import { DashboardBannerTile } from './partials/DashboardBannerTile'
import { DashboardInstitutionsCard } from './partials/DashboardInstitutionsCard'
import { DashboardListCard } from './partials/DashboardListCard'

const PAGE_TITLE = 'Dashboard'

/** The icon of each figure, by the menu feature it counts. */
const TILE_ICONS: Readonly<Record<number, AppIconComponent>> = { 34: Church, 5: Home, 6: Users, 40: Landmark, 42: UsersRound, 43: Network, 100: School }

/**
 * The dashboard of the Parish app (legacy `dashboard`, P76), in the same card language as the Diocese dashboard: a light title row (the date, the parish name, My Profile), one
 * card per figure the role may read (each opens its page), the parish details card, the banners and the latest announcements, current connect cards, councils, associations and
 * institutions as cards of equal height, and the Institutions counts card (IN4, only for a role that may read the Institution Report). The server sends only the sections the role may read; the Saint of the Day comes from the Catholic Content widget (full width under the figures, only in a build with the widget key); the gospel is deferred (P9).
 */
export default function DashboardPage() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
  const navigate = useNavigate()
  const dashboard = useDashboard()
  const institutionsCard = useDashboardInstitutionsCard()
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
    <Stack gap={5}>
      <PageToolbar
        id="txtPageTitle"
        caption={formatLongDate(todayIsoDate())}
        title={parish.parishName}
        actions={<Button id="btnMyProfile" variant="outline" startIcon={<Icon as={UserRound} />} onClick={openProfile}>My Profile</Button>}
      />
      <CardGrid>
        {figures.map((figure) => (
          <CardCell key={figure.featureId} span="3" stretch>
            <KpiCard
              id={`crdDashboardFigure${String(figure.featureId)}`}
              label={figure.label}
              value={formatCount(figure.total)}
              zero={figure.total === 0}
              icon={<Icon as={TILE_ICONS[figure.featureId] ?? Building2} size="lg" />}
              actions={<CardLink id={`lnkDashboardFigure${String(figure.featureId)}`} to={figure.path} arrow description={`View all ${figure.label.toLowerCase()}`}>View All</CardLink>}
            />
          </CardCell>
        ))}
        <Show when={catholicContentWidgetEnabled}>
          <CardCell span="12">
            <CatholicContentWidget id="widgetSaintOfTheDay" sections={['saint']} layout="compact" showDate={false} />
          </CardCell>
        </Show>
        <CardCell span="12">
          <Card id="cardDashboardParish" title="Parish Details">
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
          </Card>
        </CardCell>
        <Show when={banners.length > 0}>
          <CardCell span="12">
            <Grid cols={3}>
              {banners.map((banner) => <DashboardBannerTile key={banner.id} banner={banner} />)}
            </Grid>
          </CardCell>
        </Show>
        <Show when={access.canReadAnnouncements}>
          <DashboardListCard
            id="cardDashboardAnnouncements"
            title="Announcements"
            emptyText="No current announcements."
            viewAllPath={DASHBOARD_PATHS.announcements}
            items={announcements.map((item) => ({ id: intToText(item.id), primary: item.title, secondary: formatDate(item.dateFrom) }))}
          />
        </Show>
        <Show when={access.canReadConnectCards}>
          <DashboardListCard
            id="cardDashboardConnectCards"
            title="Connect Cards"
            emptyText="No current connect cards."
            viewAllPath={DASHBOARD_PATHS.connectCards}
            items={connectCards.map((card) => ({ id: intToText(card.id), primary: card.name, secondary: cardDates(card.dateFrom, card.dateTo) }))}
          />
        </Show>
        <Show when={access.canReadCouncils}>
          <DashboardListCard
            id="cardDashboardCouncils"
            title="Councils"
            emptyText="No councils."
            viewAllPath={DASHBOARD_PATHS.councils}
            items={ministriesOfKind(ministries, DASHBOARD_MINISTRY_KIND.council).map((item) => ({ id: intToText(item.id), primary: item.name, badge: `${formatCount(item.memberCount)} Members` }))}
          />
        </Show>
        <Show when={access.canReadAssociations}>
          <DashboardListCard
            id="cardDashboardAssociations"
            title="Groups And Associations"
            emptyText="No associations."
            viewAllPath={DASHBOARD_PATHS.associations}
            items={ministriesOfKind(ministries, DASHBOARD_MINISTRY_KIND.association).map((item) => ({ id: intToText(item.id), primary: item.name, badge: `${formatCount(item.memberCount)} Members` }))}
          />
        </Show>
        <Show when={access.canReadInstitutions}>
          <DashboardListCard
            id="cardDashboardInstitutions"
            title="Institutions"
            emptyText="No institutions."
            viewAllPath={DASHBOARD_PATHS.institutions}
            items={institutions.map((item) => ({ id: intToText(item.id), primary: item.name, secondary: `Established On ${formatDate(item.establishedOn)}` }))}
          />
        </Show>
        <Show when={institutionsCard.visible}>
          <DashboardInstitutionsCard institutions={institutionsCard.institutions} />
        </Show>
      </CardGrid>
    </Stack>
  )
  //#endregion
}