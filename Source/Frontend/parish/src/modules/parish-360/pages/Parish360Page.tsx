import { useCallback } from 'react'
import { BookMarked, Building2, CalendarDays, Church, Clock, Cross, Droplet, Flame, HandHeart, Home, Landmark, ListChecks, Mail, MapPin, Network, Phone, Ring, School, UserRound, Users, UsersRound, Wheat } from '@app/components/icons/fontAwesome'
import type { AppIconComponent } from '@app/components/icons/fontAwesome'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Grid, PageHeader, Show, Stack, Text } from '@app/components/layout'
import { Alert, EmptyState, Icon, PageSpinner } from '@app/components/ui'
import { AgendaList, BentoCell, BentoGrid, CountTileGrid, DefinitionGrid, IdentityHero, MetricCard, PanelBody, PortalCard, ProfileList } from '@app/components/portal'
import { CardLink, RegisterList, RowList, SectionPanel } from '@app/components/workspace'
import { featureAccess } from '@app/hooks/useFeatureAccess'
import { useSession } from '@app/stores/sessionStore'
import { formatDate, formatDateTime } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { intToText, joinFilled } from '@app/utilities/valueConvert'
import { useParish360 } from '../hooks/useParish360'
import {
  activityDateParts, countText, entriesOfRegister, PARISH_360_COUNTS, PARISH_360_FUNERAL_FEATURE_ID, PARISH_360_KPI_IDS, PARISH_360_ORGANIZATION_IDS, PARISH_360_PATHS, parish360Address, parish360Facts, readableRegisters,
  readableSacraments,
} from '../utils/parish360Utils'

const PAGE_TITLE = 'Parish 360 View'

/** The icon of each count, by its id. */
const COUNT_ICONS: Readonly<Record<string, AppIconComponent>> = {
  Families: Home, Members: Users, Councils: Landmark, Associations: UsersRound, Communities: Network, Programs: ListChecks, Institutions: School,
}

/** The muted line under each large count, by its id. */
const COUNT_HINTS: Readonly<Record<string, string>> = {
  Families: 'Households of this parish',
  Members: 'Registered parishioners',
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
 * The Parish 360 View (`/parish-360`, feature 111, owner decision O5): a read-only overview of the signed-in parish as a neutral bento composition inside ONE panel (`SectionPanel`: the page title band on top, light surface, no dark colours):
 * white cards on a quiet grey body, one asymmetrical 12-column grid (`BentoGrid`), each section composed for its content, the theme colour only on links, focus and hover. Row by row: the identity card (logo or monogram, the diocese and deanery
 * as a small line, the name, the address, View Parish) beside Parish At A Glance (Families and Members as large figures, View All where the role may open the list); Parish Information beside Contact Information (muted label over a medium value);
 * Community & Organizations (five equal count tiles); Clergy (an editorial profile list, the parish priest first and larger) beside Upcoming Activities (an agenda); Recent Sacramental Activity beside Bereavement & Funerals. An empty list is a
 * friendly `EmptyState`; a card whose section the role may not read leaves its neighbour the whole row. The server sends names only for the sections the role may read (a role 10 Member sees the counts but no register entry); a link is shown only
 * when the menu shows its page. The parish's schools (legacy OptionC Diocese API) are not shown yet.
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

  const { parish, access, counts, clergy, recentSacraments, upcomingActivities } = view.data
  const parishPath = linkTo(PARISH_360_PATHS.parish)
  const facts = parish360Facts(parish)
  const eyebrow = joinFilled([parish.dioceseName, parish.vicariateName], ' · ')
  const countOf = (id: string) => PARISH_360_COUNTS.filter((count) => count.id === id)
  const sacraments = readableSacraments(access)
  const funeral = readableRegisters(access).find((register) => register.featureId === PARISH_360_FUNERAL_FEATURE_ID)
  const funeralEntries = entriesOfRegister(recentSacraments, PARISH_360_FUNERAL_FEATURE_ID)
  const funeralList = funeral ? linkTo(funeral.listPath) : undefined
  const viewAll = (id: string, path: string | undefined, label: string) => (path === undefined ? undefined : <CardLink id={id} to={path} arrow description={`View all ${label}`}>View All</CardLink>)

  const pastorsPath = linkTo(PARISH_360_PATHS.ourPastors)
  const showClergy = access.canReadClergy
  const showActivities = access.canReadActivities
  const showSacraments = sacraments.length > 0
  const showFunerals = funeral !== undefined
  const infoItems = (list: typeof facts) => list.map((fact) => ({ id: fact.id, label: fact.label, value: fact.value }))

  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <SectionPanel>
        <PanelBody>
          <BentoGrid>
            <BentoCell span={7}>
              <IdentityHero
                id="crdParish360Hero"
                name={parish.parishName}
                imageSrc={toImageDataUrl(parish.logo, parish.logoContentType)}
                eyebrow={eyebrow}
                place={<Text as="span" id="txtParish360Address" tone="muted" breakWords>{parish360Address(parish)}</Text>}
                placeIcon={<Icon as={MapPin} size="sm" />}
                actions={parishPath === undefined ? undefined : <CardLink id="lnkParish360OpenParish" to={parishPath} arrow outline description="View parish details">View Parish</CardLink>}
              />
            </BentoCell>

            <BentoCell span={5} half>
              <PortalCard id="crdParish360Glance" title="Parish At A Glance" description="The size of the parish community">
                <Grid cols={2} gap={5}>
                  {PARISH_360_KPI_IDS.flatMap(countOf).map((count) => {
                    const to = linkTo(count.path)
                    return (
                      <MetricCard
                        key={count.id}
                        id={`crdParish360${count.id}`}
                        label={count.label}
                        value={countText(counts[count.countKey])}
                        zero={counts[count.countKey] === 0}
                        icon={<Icon as={COUNT_ICONS[count.id] ?? Building2} size="md" />}
                        hint={COUNT_HINTS[count.id]}
                        action={to ? <CardLink id={`lnkParish360${count.id}`} to={to} arrow description={`View all ${count.label.toLowerCase()}`}>View All</CardLink> : undefined}
                      />
                    )
                  })}
                </Grid>
              </PortalCard>
            </BentoCell>

            <BentoCell span={5} half>
              <PortalCard id="crdParish360Information" title="Parish Information" description="Who the parish is" icon={<Icon as={Church} size="md" />}>
                <DefinitionGrid items={infoItems(facts.slice(0, 4))} />
              </PortalCard>
            </BentoCell>
            <BentoCell span={7}>
              <PortalCard id="crdParish360Contact" title="Contact Information" description="How to reach the parish" icon={<Icon as={Phone} size="md" />}>
                <DefinitionGrid items={infoItems(facts.slice(4))} />
              </PortalCard>
            </BentoCell>

            <BentoCell span={12}>
              <PortalCard id="crdParish360Organizations" title="Community & Organizations" description="Groups and ministries that gather the parish" icon={<Icon as={Network} size="md" />}>
                <CountTileGrid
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
              </PortalCard>
            </BentoCell>

            <Show when={showClergy}>
              <BentoCell span={showActivities ? 5 : 12} half={showActivities}>
                <PortalCard id="crdParish360Clergy" title="Clergy" description="The parish priest and the pastors serving the parish" icon={<Icon as={UserRound} size="md" />} actions={viewAll('lnkParish360ClergyViewAll', pastorsPath, 'clergy')}>
                  {clergy.length === 0 ? (
                    <EmptyState compact title="No Parish Priest Or Clergy Assigned." icon={<Icon as={UserRound} size="md" />} />
                  ) : (
                    <ProfileList id="listParish360Clergy" items={clergy.map((person) => ({ id: intToText(person.userId), name: person.name, designation: person.roleName, contact: person.email, contactIcon: <Icon as={Mail} size="xs" />, lead: person.isParishPriest }))} />
                  )}
                </PortalCard>
              </BentoCell>
            </Show>
            <Show when={showActivities}>
              <BentoCell span={showClergy ? 7 : 12} half={showClergy}>
                <PortalCard id="crdParish360Activities" title="Upcoming Activities" description="What is next on the parish calendar" icon={<Icon as={CalendarDays} size="md" />} actions={viewAll('lnkParish360ActivitiesViewAll', linkTo(PARISH_360_PATHS.activities), 'activities')}>
                  {upcomingActivities.length === 0 ? (
                    <EmptyState compact title="No upcoming activities." description="New parish activities will appear here once they are scheduled." icon={<Icon as={CalendarDays} size="md" />} />
                  ) : (
                    <AgendaList id="listParish360Activities" items={upcomingActivities.map((activity) => ({ id: intToText(activity.id), title: activity.title, ...activityDateParts(activity.startsAt), when: formatDateTime(activity.startsAt), whenIcon: <Icon as={Clock} size="xs" />, where: activity.parentName }))} />
                  )}
                </PortalCard>
              </BentoCell>
            </Show>

            <Show when={showSacraments}>
              <BentoCell span={showFunerals ? 8 : 12}>
                <PortalCard id="crdParish360Sacraments" title="Recent Sacramental Activity" description="The latest entries of each sacramental register" icon={<Icon as={BookMarked} size="md" />}>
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
                </PortalCard>
              </BentoCell>
            </Show>
            <Show when={showFunerals}>
              <BentoCell span={showSacraments ? 4 : 12}>
                <PortalCard id="crdParish360Funerals" title="Bereavement & Funerals" description="Pastoral care for grieving families" icon={<Icon as={HandHeart} size="md" />} actions={viewAll('lnkParish360FuneralsViewAll', funeralList, 'bereavement and funerals')}>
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
                </PortalCard>
              </BentoCell>
            </Show>
          </BentoGrid>
        </PanelBody>
      </SectionPanel>
    </Stack>
  )
  //#endregion
}
