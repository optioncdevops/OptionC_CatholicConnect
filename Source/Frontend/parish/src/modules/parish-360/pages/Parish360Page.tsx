import { useCallback } from 'react'
import { Building2, Church, Cross, Droplet, Flame, HandHeart, Home, Landmark, ListChecks, Network, Ring, School, Users, UsersRound, Wheat } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Icon, PageSpinner } from '@app/components/ui'
import { Card, CardCell, CardGrid, CardLink, KpiCard, MetricGrid, PageToolbar, RegisterList, RowList } from '@app/components/workspace'
import { featureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { intToText } from '@app/utilities/valueConvert'
import { useParish360 } from '../hooks/useParish360'
import {
  countText, entriesOfRegister, PARISH_360_COUNTS, PARISH_360_FUNERAL_FEATURE_ID, PARISH_360_KPI_IDS, PARISH_360_ORGANIZATION_IDS, PARISH_360_PATHS, parish360Address, parish360Facts, readableRegisters,
  readableSacraments,
} from '../utils/parish360Utils'

const PAGE_TITLE = 'Parish 360 View'

/** The icon of each count, by its id. */
const COUNT_ICONS: Readonly<Record<string, AppIconComponent>> = {
  Cluster: Church, Families: Home, Members: Users, Councils: Landmark, Associations: UsersRound, Communities: Network, BaseCommunities: Building2, Programs: ListChecks, Institutions: School,
}

/** The neutral icon and the empty sentence of each sacrament register, by the menu feature. */
const SACRAMENT_STYLE: Readonly<Record<number, { icon: AppIconComponent; empty: string }>> = {
  9: { icon: Droplet, empty: 'No recent baptisms.' },
  10: { icon: Wheat, empty: 'No recent first communions.' },
  11: { icon: Flame, empty: 'No recent confirmations.' },
  12: { icon: Ring, empty: 'No recent marriages.' },
  14: { icon: HandHeart, empty: 'No recent anointings.' },
}

/**
 * The Parish 360 View (`/parish-360`, feature 111, owner decision O5): a read-only overview of the signed-in parish in the card language of the Diocese dashboard. The parish profile comes
 * first, then the three large figures (families, members, cluster), one panel of the six organization counts, the clergy and the upcoming activities, one panel of the recent sacramental
 * activity (the five sacraments), Bereavement And Funerals as its own pastoral card and the cluster's mission parishes. The server sends names only for the sections the role may read (a role 10
 * Member sees the counts but no register entry); a link is shown only when the menu shows its page. The parish's schools (legacy OptionC Diocese API) are not shown yet.
 */
export default function Parish360Page() {
  //#region Hooks
  const menu = useSession((state) => state.menu)
  const view = useParish360()
  //#endregion

  //#region Functions
  /** The page `path` when the menu shows it, else undefined (no link). */
  const linkTo = useCallback((path: string): string | undefined => (featureAccess(menu, path).canRead ? path : undefined), [menu])
  //#endregion

  //#region Render
  if (view.isLoading) return <PageSpinner />
  if (view.error || !view.data) {
    return (
      <Stack gap={5}>
        <PageToolbar id="txtPageTitle" title={PAGE_TITLE} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(view.error)}</Alert>
      </Stack>
    )
  }

  const { parish, access, counts, clergy, clusters, recentSacraments, upcomingActivities } = view.data
  const parishPath = linkTo(PARISH_360_PATHS.parish)
  const countOf = (id: string) => PARISH_360_COUNTS.filter((count) => count.id === id)
  const sacraments = readableSacraments(access)
  const funeral = readableRegisters(access).find((register) => register.featureId === PARISH_360_FUNERAL_FEATURE_ID)
  const funeralEntries = entriesOfRegister(recentSacraments, PARISH_360_FUNERAL_FEATURE_ID)
  const funeralList = funeral ? linkTo(funeral.listPath) : undefined
  const viewAll = (id: string, path: string | undefined, label: string) => (path === undefined ? undefined : <CardLink id={id} to={path} arrow description={`View all ${label}`}>View All</CardLink>)

  return (
    <Stack gap={5}>
      <PageToolbar id="txtPageTitle" title={PAGE_TITLE} description="The profile, community, organizations, clergy and recent activity of the parish." />
      <CardGrid>
        <CardCell span="12">
          <Card id="cardParish360Profile" title="Parish profile" actions={parishPath === undefined ? undefined : <CardLink id="lnkParish360OpenParish" to={parishPath} arrow description="View parish details">View Parish</CardLink>}>
            <Stack gap={4}>
              <Row gap={4}>
                <Avatar name={parish.parishName} src={toImageDataUrl(parish.logo, parish.logoContentType)} size="lg" />
                <Stack gap={0}>
                  <Text id="txtParish360ParishName" size="lg" weight="semibold">{parish.parishName}</Text>
                  <Text id="txtParish360Address" tone="muted">{parish360Address(parish)}</Text>
                </Stack>
              </Row>
              <Grid cols={4}>
                {parish360Facts(parish).map((fact) => <Fact key={fact.id} id={fact.id} label={fact.label} value={fact.value} />)}
              </Grid>
            </Stack>
          </Card>
        </CardCell>

        {PARISH_360_KPI_IDS.flatMap(countOf).map((count) => (
          <CardCell key={count.id} span="4" stretch>
            <KpiCard
              id={`crdParish360${count.id}`}
              label={count.label}
              value={countText(counts[count.countKey])}
              zero={counts[count.countKey] === 0}
              icon={<Icon as={COUNT_ICONS[count.id] ?? Building2} size="lg" />}
              actions={viewAll(`lnkParish360${count.id}`, linkTo(count.path), count.label.toLowerCase())}
            />
          </CardCell>
        ))}

        <CardCell span="12">
          <Card id="cardParish360Organizations" title="Community and organizations">
            <MetricGrid
              id="listParish360Organizations"
              items={PARISH_360_ORGANIZATION_IDS.flatMap(countOf).map((count) => ({ id: count.id, label: count.label, value: countText(counts[count.countKey]), zero: counts[count.countKey] === 0, to: linkTo(count.path) }))}
            />
          </Card>
        </CardCell>

        <Show when={access.canReadClergy}>
          <CardCell span="6">
            <Card id="cardParish360Clergy" title="Clergy" actions={viewAll('lnkParish360ClergyViewAll', linkTo(PARISH_360_PATHS.ourPastors), 'clergy')}>
              {clergy.length === 0 ? (
                <Text tone="muted" size="md">No pastor assigned.</Text>
              ) : (
                <RowList id="Parish360Clergy" items={clergy.map((person) => ({ id: intToText(person.userId), primary: person.name, secondary: person.email, badge: person.roleName }))} />
              )}
            </Card>
          </CardCell>
        </Show>
        <Show when={access.canReadActivities}>
          <CardCell span="6">
            <Card id="cardParish360Activities" title="Upcoming activities" actions={viewAll('lnkParish360ActivitiesViewAll', linkTo(PARISH_360_PATHS.activities), 'activities')}>
              {upcomingActivities.length === 0 ? (
                <Text tone="muted" size="md">No upcoming activities.</Text>
              ) : (
                <RowList id="Parish360Activities" items={upcomingActivities.map((activity) => ({ id: intToText(activity.id), primary: activity.title, secondary: `${formatDateTime(activity.startsAt)} | ${activity.parentName}` }))} />
              )}
            </Card>
          </CardCell>
        </Show>

        <Show when={sacraments.length > 0}>
          <CardCell span="7">
            <Card id="cardParish360Sacraments" title="Recent sacramental activity">
              <RegisterList
                id="Parish360Register"
                rows={sacraments.map((register) => {
                  const style = SACRAMENT_STYLE[register.featureId]
                  const listPath = linkTo(register.listPath)
                  return {
                    id: intToText(register.featureId),
                    title: register.title,
                    icon: <Icon as={style?.icon ?? Cross} />,
                    emptyText: style?.empty ?? 'No recent entries.',
                    viewAllPath: listPath,
                    entries: entriesOfRegister(recentSacraments, register.featureId).map((entry) => ({
                      id: intToText(entry.id),
                      primary: entry.name,
                      secondary: formatDate(entry.sacramentDate),
                      to: listPath === undefined ? undefined : register.entryPath,
                      state: { id: entry.id },
                    })),
                  }
                })}
              />
            </Card>
          </CardCell>
        </Show>
        <CardCell span={sacraments.length > 0 ? '5' : '12'}>
          <Stack gap={4}>
            <Show when={funeral !== undefined}>
              <Card id="cardParish360Funerals" title="Bereavement and funerals" actions={viewAll('lnkParish360FuneralsViewAll', funeralList, 'bereavement and funerals')}>
                {funeralEntries.length === 0 ? (
                  <Text tone="muted" size="md">No recent bereavement or funeral records.</Text>
                ) : (
                  <RowList
                    id="Parish360Funerals"
                    items={funeralEntries.map((entry) => ({
                      id: intToText(entry.id),
                      primary: entry.name,
                      secondary: formatDate(entry.sacramentDate),
                      action: funeral && funeralList !== undefined ? <CardLink id={`lnkParish360FuneralsView${intToText(entry.id)}`} to={funeral.entryPath} state={{ id: entry.id }} description={`View ${entry.name}`}>View</CardLink> : undefined,
                    }))}
                  />
                )}
              </Card>
            </Show>
            <Show when={access.canReadClusters}>
              <Card id="cardParish360Cluster" title="Cluster details" actions={viewAll('lnkParish360ClusterViewAll', linkTo(PARISH_360_PATHS.cluster), 'mission parishes')}>
                {clusters.length === 0 ? (
                  <Text tone="muted" size="md">No mission parishes.</Text>
                ) : (
                  <RowList id="Parish360Cluster" items={clusters.map((cluster) => ({ id: intToText(cluster.id), primary: cluster.name, secondary: cluster.city, badge: cluster.code }))} />
                )}
              </Card>
            </Show>
          </Stack>
        </CardCell>
      </CardGrid>
    </Stack>
  )
  //#endregion
}
