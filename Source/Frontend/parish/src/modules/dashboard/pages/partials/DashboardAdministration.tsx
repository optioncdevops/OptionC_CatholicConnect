import { Building2, Church, Home, Landmark, Network, School, Users, UsersRound } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Divider, Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Icon, Skeleton } from '@app/components/ui'
import { Card, MetricGrid, type MetricItem } from '@app/components/workspace'
import { toImageDataUrl } from '@app/utilities/imageData'
import { intToText } from '@app/utilities/valueConvert'
import type { Dashboard } from '../../types/Dashboard.types'
import { usDate } from '../../utils/dashboardContentUtils'
import { cardDates, DASHBOARD_MINISTRY_KIND, DASHBOARD_PATHS, dashboardTiles, formatCount, ministriesOfKind, parishAddress, parishFacts } from '../../utils/dashboardUtils'
import { DashboardBannerTile } from './DashboardBannerTile'
import { DashboardBlock } from './DashboardBlock'

const PAGE_TITLE = 'Dashboard'

/** The icon of each figure, by the menu feature it counts. */
const TILE_ICONS: Readonly<Record<number, AppIconComponent>> = { 34: Church, 5: Home, 6: Users, 40: Landmark, 42: UsersRound, 43: Network, 100: School }

interface DashboardAdministrationProps {
  data?: Dashboard
  isLoading: boolean
  error: unknown
}

/**
 * Parish Administration, one panel: the figures the role may read as a compact strip (each tile opens its list; one row of seven on a wide screen), the Parish Details with all their fields in
 * one compact grid, the banners, then the Connect Cards, Councils, Groups And Associations and Institutions as blocks under hairlines inside the same panel. Everything comes from the one existing
 * `Dashboard/GetDashboard` request, so the role's sections are the server's; while it loads the panel shows skeletons and when it fails an alert, without touching the other sections of the page.
 */
export function DashboardAdministration({ data, isLoading, error }: DashboardAdministrationProps) {
  //#region Render
  if (isLoading) {
    return (
      <Card id="cardDashboardAdministration" title="Parish Administration">
        <Stack gap={3}>
          <Skeleton height="lg" />
          <Skeleton height="lg" />
        </Stack>
      </Card>
    )
  }
  if (error || !data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>

  const { parish, access, tiles, banners, connectCards, ministries, institutions } = data
  const figures: MetricItem[] = dashboardTiles(tiles).map((figure) => ({
    id: intToText(figure.featureId),
    label: figure.label,
    value: formatCount(figure.total),
    zero: figure.total === 0,
    icon: <Icon as={TILE_ICONS[figure.featureId] ?? Building2} size="sm" />,
    to: figure.path,
  }))
  const lists = [
    access.canReadConnectCards ? (
      <DashboardBlock
        key="connectCards"
        id="cardDashboardConnectCards"
        title="Connect Cards"
        isLoading={false}
        error={undefined}
        emptyText="No current connect cards."
        viewAllPath={DASHBOARD_PATHS.connectCards}
        items={connectCards.map((card) => ({ id: intToText(card.id), primary: card.name, secondary: cardDates(card.dateFrom, card.dateTo) }))}
      />
    ) : null,
    access.canReadCouncils ? (
      <DashboardBlock
        key="councils"
        id="cardDashboardCouncils"
        title="Councils"
        isLoading={false}
        error={undefined}
        emptyText="No councils."
        viewAllPath={DASHBOARD_PATHS.councils}
        items={ministriesOfKind(ministries, DASHBOARD_MINISTRY_KIND.council).map((item) => ({ id: intToText(item.id), primary: item.name, badge: `${formatCount(item.memberCount)} Members` }))}
      />
    ) : null,
    access.canReadAssociations ? (
      <DashboardBlock
        key="associations"
        id="cardDashboardAssociations"
        title="Groups And Associations"
        isLoading={false}
        error={undefined}
        emptyText="No associations."
        viewAllPath={DASHBOARD_PATHS.associations}
        items={ministriesOfKind(ministries, DASHBOARD_MINISTRY_KIND.association).map((item) => ({ id: intToText(item.id), primary: item.name, badge: `${formatCount(item.memberCount)} Members` }))}
      />
    ) : null,
    access.canReadInstitutions ? (
      <DashboardBlock
        key="institutions"
        id="cardDashboardInstitutions"
        title="Institutions"
        isLoading={false}
        error={undefined}
        emptyText="No institutions."
        viewAllPath={DASHBOARD_PATHS.institutions}
        items={institutions.map((item) => ({ id: intToText(item.id), primary: item.name, secondary: `Established ${usDate(item.establishedOn)}` }))}
      />
    ) : null,
  ].filter((block) => block !== null)

  return (
    <Card id="cardDashboardAdministration" title="Parish Administration">
      <Stack gap={4}>
        <Show when={figures.length > 0}>
          <MetricGrid id="metricDashboardFigures" items={figures} dense />
        </Show>
        <Stack as="section" id="cardDashboardParish" aria-label="Parish details" gap={3}>
          <Text weight="semibold">Parish Details</Text>
          <Row gap={3}>
            <Avatar name={parish.parishName} src={toImageDataUrl(parish.logo, parish.logoContentType)} size="md" />
            <Stack gap={0}>
              <Text id="txtDashboardParishName" weight="semibold">{parish.parishName}</Text>
              <Text id="txtDashboardAddress" tone="muted">{parishAddress(parish)}</Text>
            </Stack>
          </Row>
          <Grid cols={4} gap={3}>
            {parishFacts(parish).map((fact) => <Fact key={fact.id} id={fact.id} label={fact.label} value={fact.value} />)}
            <Fact id="txtDashboardPastor" label="Parish Priest" value={parish.pastorName ?? undefined} />
            <Fact id="txtDashboardPastorEmail" label="Parish Priest Email" value={parish.pastorEmail ?? undefined} />
            <Fact id="txtDashboardPastorPhone" label="Parish Priest Phone" value={parish.pastorMobile ?? undefined} />
          </Grid>
        </Stack>
        <Show when={banners.length > 0}>
          <Grid cols={3}>
            {banners.map((banner) => <DashboardBannerTile key={banner.id} banner={banner} />)}
          </Grid>
        </Show>
        <Show when={lists.length > 0}>
          <Divider />
          <Grid cols={4} gap={6}>{lists}</Grid>
        </Show>
      </Stack>
    </Card>
  )
  //#endregion
}
