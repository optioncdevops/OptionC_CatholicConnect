import { useCallback } from 'react'
import { BookMarked, Building2, CalendarDays, Church, Cross, Droplet, Flame, HandHeart, Home, Landmark, ListChecks, MapPin, Network, Ring, School, UserRound, Users, UsersRound, Wheat } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Fact, Grid, PageHeader, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Avatar, Badge, EmptyState, Icon, PageSpinner, TertiaryCard } from '@app/components/ui'
import type { KpiTone } from '@app/components/workspace'
import { CardLink, KpiCard, MetricGrid, RegisterList, RowList, Section, SectionPanel, SectionRow } from '@app/components/workspace'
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

/** The soft colour of the card and the line beside View All of each large count, by its id (the dashboard KPI cards). */
const KPI_STYLE: Readonly<Record<string, { tone: KpiTone; hint: string }>> = {
  Families: { tone: 'primary', hint: 'Households of this parish' },
  Members: { tone: 'info', hint: 'Registered parishioners' },
  Cluster: { tone: 'warning', hint: 'Mission parishes in the cluster' },
}

/** The bottom row of a large count (the Donor dashboard KPI card): its line on the left and, when the role may open the list, View All on the right. */
const kpiActions = (linkId: string, label: string, hint: string | undefined, to: string | undefined) => (
  <>
    <Text tone="muted" size="sm">{hint ?? ''}</Text>
    {to ? <CardLink id={linkId} to={to} arrow outline description={`View all ${label.toLowerCase()}`}>View All</CardLink> : null}
  </>
)

/** The neutral icon and the empty sentence of each sacrament register, by the menu feature. */
const SACRAMENT_STYLE: Readonly<Record<number, { icon: AppIconComponent; empty: string }>> = {
  9: { icon: Droplet, empty: 'No recent baptisms.' },
  10: { icon: Wheat, empty: 'No recent first communions.' },
  11: { icon: Flame, empty: 'No recent confirmations.' },
  12: { icon: Ring, empty: 'No recent marriages.' },
  14: { icon: HandHeart, empty: 'No recent anointings.' },
}

/**
 * The Parish 360 View (`/parish-360`, feature 111, owner decision O5): a read-only overview of the signed-in parish laid out like a form page: ONE panel (`SectionPanel`: the page title band on top,
 * light surface, no dark colours) whose sections are separated by hairlines and share one header (soft icon tile, bold title, one description line, 2 px rule, View All at the end). In order: Parish
 * Profile (identity, pills, the Parish and Contact facts in two soft boxes), Parish At A Glance (three dashboard KPI cards, View All where the role may open the list), Community And Organizations (icon tiles), Clergy beside Upcoming
 * Activities, Recent Sacramental Activity (the five sacraments as tiles) and Bereavement And Funerals beside Cluster Details. An empty list is a friendly `EmptyState`. The server sends names only for
 * the sections the role may read (a role 10 Member sees the counts but no register entry); a link is shown only when the menu shows its page. The parish's schools (legacy OptionC Diocese API) are not shown yet.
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
      <Stack gap={6}>
        <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(view.error)}</Alert>
      </Stack>
    )
  }

  const { parish, access, counts, clergy, clusters, recentSacraments, upcomingActivities } = view.data
  const parishPath = linkTo(PARISH_360_PATHS.parish)
  const facts = parish360Facts(parish)
  const pills = [parish.dioceseName, parish.vicariateName].filter((pill): pill is string => Boolean(pill))
  const countOf = (id: string) => PARISH_360_COUNTS.filter((count) => count.id === id)
  const sacraments = readableSacraments(access)
  const funeral = readableRegisters(access).find((register) => register.featureId === PARISH_360_FUNERAL_FEATURE_ID)
  const funeralEntries = entriesOfRegister(recentSacraments, PARISH_360_FUNERAL_FEATURE_ID)
  const funeralList = funeral ? linkTo(funeral.listPath) : undefined
  const viewAll = (id: string, path: string | undefined, label: string) => (path === undefined ? undefined : <CardLink id={id} to={path} arrow description={`View all ${label}`}>View All</CardLink>)

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <SectionPanel>
        <Section
          id="secParish360Profile"
          title="Parish Profile"
          description="Who the parish is and how to reach it"
          icon={<Icon as={Church} size="lg" />}
          actions={parishPath === undefined ? undefined : <CardLink id="lnkParish360OpenParish" to={parishPath} arrow description="View parish details">View Parish</CardLink>}
        >
          <Stack gap={5}>
            <Row gap={4}>
              <Avatar name={parish.parishName} src={toImageDataUrl(parish.logo, parish.logoContentType)} size="lg" />
              <Stack gap={1}>
                <Text id="txtParish360ParishName" size="lg" weight="semibold">{parish.parishName}</Text>
                <Row gap={1}>
                  <Icon as={MapPin} size="sm" />
                  <Text id="txtParish360Address" tone="muted">{parish360Address(parish)}</Text>
                </Row>
                <Row gap={2} wrap>{pills.map((pill) => <Badge key={pill} tone="primary">{pill}</Badge>)}</Row>
              </Stack>
            </Row>
            <Grid cols={2}>
              <TertiaryCard title="Parish">
                <Grid cols={2}>
                  {facts.slice(0, 4).map((fact) => <Fact key={fact.id} id={fact.id} label={fact.label} value={fact.value} />)}
                </Grid>
              </TertiaryCard>
              <TertiaryCard title="Contact">
                <Grid cols={2}>
                  {facts.slice(4).map((fact) => <Fact key={fact.id} id={fact.id} label={fact.label} value={fact.value} />)}
                </Grid>
              </TertiaryCard>
            </Grid>
          </Stack>
        </Section>

        <Section id="secParish360Glance" title="Parish At A Glance" description="The size of the parish community" icon={<Icon as={Cross} size="lg" />}>
          <Grid cols={3}>
            {PARISH_360_KPI_IDS.flatMap(countOf).map((count) => (
              <KpiCard
                key={count.id}
                id={`crdParish360${count.id}`}
                label={count.label}
                value={countText(counts[count.countKey])}
                zero={counts[count.countKey] === 0}
                tone={KPI_STYLE[count.id]?.tone}
                icon={<Icon as={COUNT_ICONS[count.id] ?? Building2} size="lg" />}
                actions={kpiActions(`lnkParish360${count.id}`, count.label, KPI_STYLE[count.id]?.hint, linkTo(count.path))}
              />
            ))}
          </Grid>
        </Section>

        <Section id="secParish360Organizations" title="Community And Organizations" description="Groups and ministries that gather the parish" icon={<Icon as={Network} size="lg" />}>
          <MetricGrid
            id="listParish360Organizations"
            items={PARISH_360_ORGANIZATION_IDS.flatMap(countOf).map((count) => ({
              id: count.id,
              label: count.label,
              value: countText(counts[count.countKey]),
              zero: counts[count.countKey] === 0,
              icon: <Icon as={COUNT_ICONS[count.id] ?? Building2} size="md" />,
              to: linkTo(count.path),
            }))}
          />
        </Section>

        <SectionRow>
          <Show when={access.canReadClergy}>
            <Section id="secParish360Clergy" title="Clergy" description="The parish priest and the pastors serving the parish" icon={<Icon as={UserRound} size="lg" />} actions={viewAll('lnkParish360ClergyViewAll', linkTo(PARISH_360_PATHS.ourPastors), 'clergy')}>
              {clergy.length === 0 ? (
                <EmptyState compact title="No Parish Priest Or Clergy Assigned." icon={<Icon as={UserRound} size="md" />} />
              ) : (
                <RowList id="Parish360Clergy" items={clergy.map((person) => ({ id: intToText(person.userId), leading: <Avatar name={person.name} size="md" />, primary: person.name, secondary: person.email, badge: person.roleName }))} />
              )}
            </Section>
          </Show>
          <Show when={access.canReadActivities}>
            <Section id="secParish360Activities" title="Upcoming Activities" description="What is next on the parish calendar" icon={<Icon as={CalendarDays} size="lg" />} actions={viewAll('lnkParish360ActivitiesViewAll', linkTo(PARISH_360_PATHS.activities), 'activities')}>
              {upcomingActivities.length === 0 ? (
                <EmptyState compact title="No upcoming activities." icon={<Icon as={CalendarDays} size="md" />} />
              ) : (
                <RowList id="Parish360Activities" items={upcomingActivities.map((activity) => ({ id: intToText(activity.id), primary: activity.title, secondary: `${formatDateTime(activity.startsAt)} | ${activity.parentName}` }))} />
              )}
            </Section>
          </Show>
        </SectionRow>

        <Show when={sacraments.length > 0}>
          <Section id="secParish360Sacraments" title="Recent Sacramental Activity" description="The latest entries of each sacramental register" icon={<Icon as={BookMarked} size="lg" />}>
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
          </Section>
        </Show>

        <SectionRow>
          <Show when={funeral !== undefined}>
            <Section id="secParish360Funerals" title="Bereavement And Funerals" description="Pastoral care for grieving families" icon={<Icon as={HandHeart} size="lg" />} actions={viewAll('lnkParish360FuneralsViewAll', funeralList, 'bereavement and funerals')}>
              {funeralEntries.length === 0 ? (
                <EmptyState compact title="No recent bereavement or funeral records." icon={<Icon as={HandHeart} size="md" />} />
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
            </Section>
          </Show>
          <Show when={access.canReadClusters}>
            <Section id="secParish360Cluster" title="Cluster Details" description="Mission parishes served with this parish" icon={<Icon as={Church} size="lg" />} actions={viewAll('lnkParish360ClusterViewAll', linkTo(PARISH_360_PATHS.cluster), 'mission parishes')}>
              {clusters.length === 0 ? (
                <EmptyState compact title="No mission parishes." icon={<Icon as={Church} size="md" />} />
              ) : (
                <RowList id="Parish360Cluster" items={clusters.map((cluster) => ({ id: intToText(cluster.id), primary: cluster.name, secondary: cluster.city, badge: cluster.code }))} />
              )}
            </Section>
          </Show>
        </SectionRow>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
