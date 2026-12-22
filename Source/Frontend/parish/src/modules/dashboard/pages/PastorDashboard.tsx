import { Bell, Building, Building2, Church, ClipboardList, Cross, Droplet, Flame, HeartPulse, Home, Landmark, Network, Ring, School, UserCheck, UserRound, Users, UsersRound, Wheat } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { CatholicContentWidget, catholicContentWidgetEnabled } from '@app/components/integrations'
import { BentoCell, BentoGrid, CountTileGrid, DateSquare, DefinitionGrid, FeedList, PageGreeting, PortalCard, QuietIconTile, RosterList, ScrollPanel, SectionHeading } from '@app/components/portal'
import type { BentoSpan } from '@app/components/portal'
import { Alert, Avatar, EmptyState, Icon, PageSpinner } from '@app/components/ui'
import { CardLink, WidgetFrame } from '@app/components/workspace'
import { usePageTitle } from '@app/hooks/usePageTitle'
import { useSession } from '@app/stores/sessionStore'
import { useTheme } from '@app/stores/themeStore'
import { formatDate, formatLongDate } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { useDashboard } from '../hooks/useDashboard'
import { useDashboardInstitutionsCard } from '../hooks/useDashboardInstitutionsCard'
import { useParishMoment } from '../hooks/useParishMoment'
import { cardDates, DASHBOARD_MINISTRY_KIND, DASHBOARD_PATHS, DASHBOARD_SACRAMENT_TILES, dashboardTiles, formatCount, dateTileParts, ministriesOfKind, parishAddress, parishContactFacts, parishFacts } from '../utils/dashboardUtils'
import { DASHBOARD_WIDGET_ACCENT } from '../validators/Dashboard.validator'
import { DashboardBannerTile } from './partials/DashboardBannerTile'
import { DashboardInstitutionsCard } from './partials/DashboardInstitutionsCard'

const PAGE_TITLE = 'Dashboard'

/** The icon of each figure, by the menu feature it counts. */
const TILE_ICONS: Readonly<Record<number, AppIconComponent>> = {
  34: Church, 303: Building, 5: Home, 6: Users, 36: UserCheck, 37: UserRound, 40: Landmark, 42: UsersRound, 43: Network, 100: School,
  9: Droplet, 10: Wheat, 11: Flame, 12: Ring, 14: HeartPulse, 15: Cross,
}

/** The columns a row of `count` cards takes on a wide screen: a full row for one, halves for two, thirds for three. */
const spanOf = (count: number): BentoSpan => (count >= 3 ? 4 : count === 2 ? 6 : 12)

/**
 * The dashboard of the Parish app (legacy `dashboard`, P76) as a neutral bento workspace: white cards on the page, an asymmetrical 12-column grid and no colour but the theme on links and focus. Top to bottom: the pastoral welcome (today's date,
 * the signed-in user's name, the role and the parish), Parish At A Glance (one equal tile per figure the role may read, each opens its page), the parish identity with its details and Contact Information beside the Saint of the Day (the
 * Catholic Content widget, only in a build with the widget key), the banners, the latest announcements beside the current connect cards, the Parish Community & Engagement area (councils, groups and associations, institutions) and the Institutions
 * report card (IN4, only for a role that may read the Institution Report). The server sends only the sections the role may read; a card the role may not read leaves its neighbours the whole row. The gospel is deferred (P9).
 */
export function PastorDashboard() {
  //#region Hooks
  usePageTitle(PAGE_TITLE)
  const dashboard = useDashboard()
  const institutionsCard = useDashboardInstitutionsCard()
  const { today } = useParishMoment()
  const user = useSession((state) => state.user)
  const theme = useTheme((state) => state.mode)
  //#endregion

  //#region Render
  if (dashboard.isLoading) return <PageSpinner />
  if (dashboard.error || !dashboard.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(dashboard.error)}</Alert>

  const { parish, access, tiles, banners, announcements, connectCards, ministries, institutions } = dashboard.data
  const figures = dashboardTiles(tiles)
  const sacraments = dashboardTiles(tiles, DASHBOARD_SACRAMENT_TILES)
  const countTiles = (items: typeof figures) => items.map((figure) => ({
    id: String(figure.featureId),
    label: figure.label,
    value: formatCount(figure.total),
    zero: figure.total === 0,
    icon: <Icon as={TILE_ICONS[figure.featureId] ?? Building2} size="md" />,
    to: figure.path,
  }))
  const accent = theme === 'dark' ? DASHBOARD_WIDGET_ACCENT.dark : DASHBOARD_WIDGET_ACCENT.light
  const userName = (user?.name ?? '').trim()
  const community = [access.canReadCouncils, access.canReadAssociations, access.canReadInstitutions].filter(Boolean).length
  const communitySpan = spanOf(community)
  const viewAll = (id: string, path: string, label: string) => <CardLink id={id} to={path} arrow description={`View all ${label}`}>View All</CardLink>

  return (
    <Stack gap={5}>
      <PageGreeting titleId="txtPageTitle" eyebrow={formatLongDate(today)} title={userName === '' ? 'Welcome' : `Welcome, ${userName}`}>
        <Text id="txtDashboardParish" size="lg" weight="semibold" tone="primary">{parish.parishName}</Text>
        {user?.role ? <Text id="txtDashboardRole" tone="muted" size="md">{user.role}</Text> : null}
      </PageGreeting>

      <BentoGrid>
        <Show when={figures.length > 0}>
          <BentoCell span={12}>
            <PortalCard id="cardDashboardGlance" title="Parish At A Glance" description="Your parish in numbers" icon={<Icon as={Church} size="md" />}>
            <CountTileGrid
              id="listDashboardFigures"
              neutral
              columns={figures.length >= 6 ? 6 : figures.length === 5 ? 5 : figures.length === 4 ? 4 : 3}
              items={countTiles(figures)}
            />
            </PortalCard>
          </BentoCell>
        </Show>

        <Show when={sacraments.length > 0}>
          <BentoCell span={12}>
            <PortalCard id="cardDashboardSacraments" title="Sacraments" description="Entries of the sacramental registers" icon={<Icon as={Cross} size="md" />}>
              <CountTileGrid id="listDashboardSacraments" neutral columns={sacraments.length >= 6 ? 6 : sacraments.length === 5 ? 5 : sacraments.length === 4 ? 4 : 3} items={countTiles(sacraments)} />
            </PortalCard>
          </BentoCell>
        </Show>

        <BentoCell span={catholicContentWidgetEnabled ? 8 : 12}>
          <PortalCard id="cardDashboardParish" title="Parish Details" description="Identity and contact information" icon={<Icon as={Building2} size="md" />}>
            <Row gap={4}>
              <Avatar name={parish.parishName} src={toImageDataUrl(parish.logo, parish.logoContentType)} size="lg" />
              <Stack gap={0}>
                <Text id="txtDashboardParishName" size="lg" weight="semibold" breakWords>{parish.parishName}</Text>
                <Text as="span" id="txtDashboardAddress" tone="muted" breakWords>{parishAddress(parish)}</Text>
              </Stack>
            </Row>
            <DefinitionGrid columns={3} items={parishFacts(parish)} />
            <Stack gap={3}>
              <Text weight="semibold">Contact Information</Text>
              <DefinitionGrid columns={3} items={parishContactFacts(parish)} />
            </Stack>
          </PortalCard>
        </BentoCell>
        <Show when={catholicContentWidgetEnabled}>
          <BentoCell span={4}>
            <PortalCard id="cardDashboardSaint" title="Saint Of The Day" description="Today's inspiration" icon={<Icon as={Church} size="md" />}>
              <ScrollPanel label="Saint Of The Day"><WidgetFrame><CatholicContentWidget id="widgetSaintOfTheDay" sections={['saint']} layout="card" headingLevel={4} showDate={false} cardStyle="flat" accentBar="none" headerStyle="hidden" accent={accent} /></WidgetFrame></ScrollPanel>
            </PortalCard>
          </BentoCell>
        </Show>

        <Show when={banners.length > 0}>
          <BentoCell span={12}>
            <Grid cols={3}>
              {banners.map((banner) => <DashboardBannerTile key={banner.id} banner={banner} />)}
            </Grid>
          </BentoCell>
        </Show>

        <Show when={access.canReadAnnouncements}>
          <BentoCell span={access.canReadConnectCards ? 8 : 12} half={access.canReadConnectCards}>
            <PortalCard id="cardDashboardAnnouncements" title="Announcements" description="The latest news from the parish" icon={<Icon as={Bell} size="md" />} actions={viewAll('lnkcardDashboardAnnouncementsViewAll', DASHBOARD_PATHS.announcements, 'announcements')}>
              {announcements.length === 0 ? (
                <EmptyState compact title="No current announcements." icon={<Icon as={Bell} size="md" />} />
              ) : (
                <FeedList id="cardDashboardAnnouncements" items={announcements.map((item) => ({ id: intToText(item.id), title: item.title, meta: formatDate(item.dateFrom), leading: <DateSquare {...dateTileParts(item.dateFrom)} /> }))} />
              )}
            </PortalCard>
          </BentoCell>
        </Show>
        <Show when={access.canReadConnectCards}>
          <BentoCell span={access.canReadAnnouncements ? 4 : 12} half={access.canReadAnnouncements}>
            <PortalCard id="cardDashboardConnectCards" title="Connect Cards" description="Cards open to the parish now" icon={<Icon as={ClipboardList} size="md" />} actions={viewAll('lnkcardDashboardConnectCardsViewAll', DASHBOARD_PATHS.connectCards, 'connect cards')}>
              {connectCards.length === 0 ? (
                <EmptyState compact title="No current connect cards." icon={<Icon as={ClipboardList} size="md" />} />
              ) : (
                <FeedList id="cardDashboardConnectCards" items={connectCards.map((card) => ({ id: intToText(card.id), title: card.name, meta: cardDates(card.dateFrom, card.dateTo), leading: <QuietIconTile><Icon as={ClipboardList} size="sm" /></QuietIconTile> }))} />
              )}
            </PortalCard>
          </BentoCell>
        </Show>

        <Show when={community > 0}>
          <BentoCell span={12}>
            <SectionHeading id="hdgDashboardCommunity" title="Parish Community & Engagement" description="The councils, groups and institutions that gather the parish." />
          </BentoCell>
        </Show>
        <Show when={access.canReadCouncils}>
          <BentoCell span={communitySpan} half={community !== 3}>
            <PortalCard id="cardDashboardCouncils" title="Councils" description="Governance and advice" icon={<Icon as={Landmark} size="md" />} actions={viewAll('lnkcardDashboardCouncilsViewAll', DASHBOARD_PATHS.councils, 'councils')}>
              {ministriesOfKind(ministries, DASHBOARD_MINISTRY_KIND.council).length === 0 ? (
                <EmptyState compact title="No councils." icon={<Icon as={Landmark} size="md" />} />
              ) : (
                <RosterList id="cardDashboardCouncils" items={ministriesOfKind(ministries, DASHBOARD_MINISTRY_KIND.council).map((item) => ({ id: intToText(item.id), primary: item.name, meta: `${formatCount(item.memberCount)} Members`, leading: <QuietIconTile><Icon as={Landmark} size="sm" /></QuietIconTile> }))} />
              )}
            </PortalCard>
          </BentoCell>
        </Show>
        <Show when={access.canReadAssociations}>
          <BentoCell span={communitySpan} half={community !== 3}>
            <PortalCard id="cardDashboardAssociations" title="Groups & Associations" description="Ministries and fellowship" icon={<Icon as={UsersRound} size="md" />} actions={viewAll('lnkcardDashboardAssociationsViewAll', DASHBOARD_PATHS.associations, 'groups and associations')}>
              {ministriesOfKind(ministries, DASHBOARD_MINISTRY_KIND.association).length === 0 ? (
                <EmptyState compact title="No associations." icon={<Icon as={UsersRound} size="md" />} />
              ) : (
                <RosterList id="cardDashboardAssociations" items={ministriesOfKind(ministries, DASHBOARD_MINISTRY_KIND.association).map((item) => ({ id: intToText(item.id), primary: item.name, secondary: `${formatCount(item.memberCount)} Members`, leading: <QuietIconTile><Icon as={UsersRound} size="sm" /></QuietIconTile> }))} />
              )}
            </PortalCard>
          </BentoCell>
        </Show>
        <Show when={access.canReadInstitutions}>
          <BentoCell span={communitySpan} half={community !== 3}>
            <PortalCard id="cardDashboardInstitutions" title="Institutions" description="Schools and works of the parish" icon={<Icon as={School} size="md" />} actions={viewAll('lnkcardDashboardInstitutionsViewAll', DASHBOARD_PATHS.institutions, 'institutions')}>
              {institutions.length === 0 ? (
                <EmptyState compact title="No institutions." icon={<Icon as={School} size="md" />} />
              ) : (
                <RosterList id="cardDashboardInstitutions" items={institutions.map((item) => ({ id: intToText(item.id), primary: item.name, secondary: joinFilled(['Established', formatDate(item.establishedOn)], ' '), leading: <QuietIconTile><Icon as={School} size="sm" /></QuietIconTile> }))} />
              )}
            </PortalCard>
          </BentoCell>
        </Show>

        <Show when={institutionsCard.visible}>
          <BentoCell span={12}>
            <DashboardInstitutionsCard institutions={institutionsCard.institutions} />
          </BentoCell>
        </Show>
      </BentoGrid>
    </Stack>
  )
  //#endregion
}
