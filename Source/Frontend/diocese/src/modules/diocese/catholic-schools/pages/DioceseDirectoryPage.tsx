import { useEffect, useMemo, useRef, useState } from 'react'
import { notify } from '@app/components/feedback'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { InputField } from '@app/components/formControls'
import { Globe, MapPin, Phone, Printer, Search } from '@app/components/icons/fontAwesome'
import { FilterBar, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, SecondaryCard, Skeleton, TextLink, Tooltip } from '@app/components/ui'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { useDioceseDirectory } from '../hooks/useCatholicSchools'
import type { UsDiocese, UsDioceseKind } from '../types/CatholicSchool.types'
import { DIOCESE_CARD_PAGE_SIZE, NO_DIOCESE_FILTERS, dioceseStates, dioceseTelUrl, filterDioceses, hasDioceseFilters } from '../utils/catholicSchoolUtils'
import type { DioceseFilters } from '../utils/catholicSchoolUtils'

const PAGE_TITLE = 'Diocese Directory'

/** The placeholder cards shown while the directory loads. */
const LOADING_CARDS = ['a', 'b', 'c', 'd', 'e', 'f']

/** The kind filter: every kind, or one of the two the directory names. */
const KIND_OPTIONS = [
  { value: 'diocese', label: 'Diocese' },
  { value: 'archdiocese', label: 'Archdiocese' },
  { value: 'other', label: 'Other' },
]

/** The badge text of a kind; an eparchy or any other name shows no badge. */
const KIND_LABEL: Record<UsDioceseKind, string> = { diocese: 'Diocese', archdiocese: 'Archdiocese', other: '' }

/** How long the check mark of a copied phone number stays, in milliseconds. */
const COPIED_MS = 2000

/**
 * The contact list of every diocese of the United States from the legacy school system (legacy `/us-diocese-directory`; menu "Diocese" >
 * "Diocese Directory", feature 45), shown as cards: the name and kind, city and state, main phone (a call link with a copy button), fax, office
 * address, and the official website opened in a new tab. Read only. The legacy answer holds every diocese in one call and cannot be paged, so the
 * search (name, city, state, address or phone; ignoring case and accents), the kind and the state filters run together in the browser and Show More
 * adds the next cards. The counts come from the answer itself.
 */
export default function DioceseDirectoryPage() {
  //#region Hooks
  const { data, isLoading, error } = useDioceseDirectory()
  //#endregion

  //#region States
  const [filters, setFilters] = useState<DioceseFilters>(NO_DIOCESE_FILTERS)
  const [visible, setVisible] = useState(DIOCESE_CARD_PAGE_SIZE)
  //#endregion

  //#region Functions
  const all = useMemo(() => data ?? [], [data])
  const matches = useMemo(() => filterDioceses(all, filters), [all, filters])
  const states = useMemo(() => dioceseStates(all).map((state) => ({ value: state, label: state })), [all])
  const shown = matches.slice(0, visible)
  const counts = useMemo(() => {
    const count = (kind: UsDioceseKind) => all.filter((diocese) => diocese.kind === kind).length
    return { total: all.length, diocese: count('diocese'), archdiocese: count('archdiocese'), other: count('other') }
  }, [all])
  //#endregion

  //#region Handlers
  /** Every change of a filter starts again from the first cards. */
  const changeFilters = (change: Partial<DioceseFilters>) => {
    setFilters((current) => ({ ...current, ...change }))
    setVisible(DIOCESE_CARD_PAGE_SIZE)
  }

  const clearFilters = () => {
    setFilters(NO_DIOCESE_FILTERS)
    setVisible(DIOCESE_CARD_PAGE_SIZE)
  }
  //#endregion

  //#region Render
  return (
    <Stack gap={6}>
      <PageHeader id="txtPageTitle" title={PAGE_TITLE} />
      <Show when={error}>
        <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(error)}</Alert>
      </Show>
      <PagePanel>
        <Grid cols={4}>
          <StatCard id="cardDioceseTotal" label="Total Records" value={isLoading ? '-' : intToText(counts.total)} icon={<Icon as={Landmark} />} muted={isLoading || counts.total === 0} />
          <StatCard id="cardDioceseDioceses" label="Dioceses" value={isLoading ? '-' : intToText(counts.diocese)} icon={<Icon as={Church} />} muted={isLoading || counts.diocese === 0} />
          <StatCard id="cardDioceseArchdioceses" label="Archdioceses" value={isLoading ? '-' : intToText(counts.archdiocese)} icon={<Icon as={Church} />} muted={isLoading || counts.archdiocese === 0} />
          <StatCard id="cardDioceseOther" label="Other" value={isLoading ? '-' : intToText(counts.other)} icon={<Icon as={Building2} />} muted={isLoading || counts.other === 0} />
        </Grid>
        <FilterBar wide>
          <InputField
            id="txtSearchDioceses"
            label="Search"
            type="search"
            startIcon={<Icon as={Search} />}
            placeholder="Search By Name, City Or State"
            value={filters.text}
            onChange={(event) => { changeFilters({ text: event.target.value }) }}
          />
          <Select id="ddlDioceseKind" label="Type" placeholder="All Types" searchable={false} options={KIND_OPTIONS} value={filters.kind === '' ? null : filters.kind} onChange={(value) => { changeFilters({ kind: value === 'diocese' || value === 'archdiocese' || value === 'other' ? value : '' }) }} />
          <Select id="ddlDioceseState" label="State" placeholder="All States" options={states} value={filters.state === '' ? null : filters.state} onChange={(value) => { changeFilters({ state: value ?? '' }) }} />
          <FilterAction flush>
            <Button id="btnClearDioceseFilters" variant="outline" startIcon={<Icon as={RotateCcw} />} disabled={!hasDioceseFilters(filters)} onClick={clearFilters}>Clear Filters</Button>
          </FilterAction>
        </FilterBar>
        {isLoading ? (
          <Grid cols="cards-3">
            {LOADING_CARDS.map((key) => <Skeleton key={key} height="lg" />)}
          </Grid>
        ) : matches.length === 0 ? (
          <Show when={!error}>
            <EmptyState title="No Records Found" description={hasDioceseFilters(filters) ? 'Try a different search or clear the filters.' : 'The school system lists no diocese.'} />
          </Show>
        ) : (
          <Stack gap={4}>
            <Text id="txtDioceseCount" tone="muted">{`Showing ${String(shown.length)} Of ${String(matches.length)}${matches.length === all.length ? '' : ` (${String(all.length)} Total)`}`}</Text>
            <Grid cols="cards-3">
              {shown.map((diocese, index) => <DioceseCard key={diocese.key} diocese={diocese} position={index + 1} />)}
            </Grid>
            <Show when={shown.length < matches.length}>
              <Row justify="center">
                <Button id="btnShowMoreDioceses" variant="outline" onClick={() => { setVisible((current) => current + DIOCESE_CARD_PAGE_SIZE) }}>Show More</Button>
              </Row>
            </Show>
          </Stack>
        )}
      </PagePanel>
    </Stack>
  )
  //#endregion
}

/**
 * One diocese card (its ids carry its position in the shown list): the name with its kind, city and state, then Main Phone (a call link and a copy
 * button), Fax Number and Office Address (a dash when the school system has none), and the website link (opened in a new tab) when it has one.
 */
function DioceseCard({ diocese, position }: { diocese: UsDiocese; position: number }) {
  //#region Hooks
  const [copied, setCopied] = useState(false)
  const timer = useRef<number | undefined>(undefined)
  useEffect(() => () => { window.clearTimeout(timer.current) }, [])
  //#endregion

  //#region Functions
  const place = [diocese.city, diocese.state].filter((part) => part !== '').join(', ')
  const tel = dioceseTelUrl(diocese.phone)
  const kindLabel = KIND_LABEL[diocese.kind]
  //#endregion

  //#region Handlers
  /** Copies the phone number; the icon turns into a check mark for a moment, and a refused copy shows the browser's own text in a toast. */
  const copyPhone = async () => {
    try {
      await navigator.clipboard.writeText(diocese.phone)
      setCopied(true)
      window.clearTimeout(timer.current)
      timer.current = window.setTimeout(() => { setCopied(false) }, COPIED_MS)
    } catch (e) {
      notify.failure(PAGE_TITLE, e)
    }
  }
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id={`sectionDiocese${String(position)}`}
      title={diocese.name}
      strongDividers
      footer={
        <Show when={diocese.website !== ''}>
          <Row gap={3} wrap>
            <Button
              id={`btnDioceseWebsite${String(position)}`}
              variant="outline"
              size="sm"
              startIcon={<Icon as={Globe} />}
              aria-label={`Website Of ${diocese.name}`}
              onClick={() => { openInNewTab(diocese.website) }}
            >
              Website
            </Button>
            <TextLink id={`lnkDioceseWebsite${String(position)}`} href={diocese.website}>{diocese.website}</TextLink>
          </Row>
        </Show>
      }
    >
      <Stack gap={3}>
        <Grid cols={2}>
        <Row gap={2} align="start">
          <Icon as={Phone} label="Main Phone" />
          <Stack gap={0}>
            <Text as="span" size="xs" tone="muted">Main Phone</Text>
            <Row gap={1}>
              {tel === '' ? <Text as="span">-</Text> : <TextLink id={`lnkDiocesePhone${String(position)}`} href={tel}>{diocese.phone}</TextLink>}
              <Show when={tel !== ''}>
                <IconButton id={`ibtnCopyDiocesePhone${String(position)}`} label={`Copy Phone Number Of ${diocese.name}`} tip="Copy" size="xs" tone={copied ? 'success' : 'neutral'} icon={<Icon as={copied ? Check : Copy} size="xs" />} onClick={() => { void copyPhone() }} />
              </Show>
            </Row>
          </Stack>
        </Row>
        <Row gap={2} align="start">
          <Icon as={Printer} label="Fax Number" />
          <Stack gap={0}>
            <Text as="span" size="xs" tone="muted">Fax Number</Text>
            <Text as="span">{diocese.fax === '' ? '-' : diocese.fax}</Text>
          </Stack>
        </Row>
        </Grid>
        <Row gap={2} align="start">
          <Icon as={Mail} label="Office Email" />
          <Stack gap={0}>
            <Text as="span" size="xs" tone="muted">Office Email</Text>
            {diocese.email === '' ? <Text as="span">-</Text> : <TextLink id={`lnkDioceseEmail${String(position)}`} href={`mailto:${diocese.email}`}>{diocese.email}</TextLink>}
          </Stack>
        </Row>
        <Row gap={2} align="start">
          <Icon as={Globe} label="Website" />
          <Stack gap={0}>
            <Text as="span" size="xs" tone="muted">Website</Text>
            {diocese.website === '' ? <Text as="span">-</Text> : <TextLink id={`lnkDioceseWebsite${String(position)}`} href={diocese.website}>{diocese.website}</TextLink>}
          </Stack>
        </Row>
        <Row gap={2} align="start">
          <Icon as={MapPin} label="Address" />
          <Tooltip content={diocese.address} fill>
            <Text as="span" truncate>{diocese.address === '' ? '-' : diocese.address}</Text>
          </Tooltip>
        </Row>
      </Stack>
    </SecondaryCard>
  )
  //#endregion
}
