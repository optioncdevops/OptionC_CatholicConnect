import { useMemo, useState } from 'react'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { InputField } from '@app/components/formControls'
import { Globe, MapPin, Phone, Printer, Search } from '@app/components/icons/fontAwesome'
import { FilterBar, Grid, PageHeader, PagePanel, Row, Show, Stack, Text } from '@app/components/layout'
import { Alert, Button, EmptyState, Icon, SecondaryCard, Skeleton, TextLink, Tooltip } from '@app/components/ui'
import { openInNewTab } from '@app/utilities/openInNewTab'
import { useDioceseDirectory } from '../hooks/useCatholicSchools'
import type { UsDiocese } from '../types/CatholicSchool.types'
import { DIOCESE_CARD_PAGE_SIZE, filterDioceses } from '../utils/catholicSchoolUtils'

const PAGE_TITLE = 'Diocese Directory'

/** The placeholder cards shown while the directory loads. */
const LOADING_CARDS = ['a', 'b', 'c', 'd', 'e', 'f']

/**
 * The contact list of every diocese of the United States from the legacy school system (legacy `/us-diocese-directory`; menu "Diocese" >
 * "Diocese Directory", feature 45), shown as cards: the name, phone, fax and address, and the website opened in a new tab. Read only; about two
 * hundred dioceses arrive in one answer (each card shows its website address beside the Website button), so the search (part of the name, ignoring case and accents) runs in the browser and Show More adds the
 * next cards.
 */
export default function DioceseDirectoryPage() {
  //#region Hooks
  const { data, isLoading, error } = useDioceseDirectory()
  //#endregion

  //#region States
  const [text, setText] = useState('')
  const [visible, setVisible] = useState(DIOCESE_CARD_PAGE_SIZE)
  //#endregion

  //#region Functions
  const matches = useMemo(() => filterDioceses(data ?? [], text), [data, text])
  const shown = matches.slice(0, visible)
  //#endregion

  //#region Handlers
  const changeText = (value: string) => {
    setText(value)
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
        <FilterBar>
          <InputField
            id="txtSearchDioceses"
            label="Search"
            type="search"
            startIcon={<Icon as={Search} />}
            placeholder="Search a directory"
            value={text}
            onChange={(event) => { changeText(event.target.value) }}
          />
        </FilterBar>
        {isLoading ? (
          <Grid cols="cards-3">
            {LOADING_CARDS.map((key) => <Skeleton key={key} height="lg" />)}
          </Grid>
        ) : matches.length === 0 ? (
          <Show when={!error}>
            <EmptyState title="No Records Found" description={text.trim() === '' ? 'The school system lists no diocese.' : 'Try a different search.'} />
          </Show>
        ) : (
          <Stack gap={4}>
            <Text id="txtDioceseCount" tone="muted">{`Showing ${String(shown.length)} Of ${String(matches.length)}`}</Text>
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

/** One diocese card (its ids carry its position in the shown list): phone, fax and address (a dash when the school system has none), and Website when it has one. */
function DioceseCard({ diocese, position }: { diocese: UsDiocese; position: number }) {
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
      <Stack gap={2}>
        <Row gap={2} align="start">
          <Icon as={Phone} label="Phone" />
          <Text as="span">{diocese.phone === '' ? '-' : diocese.phone}</Text>
        </Row>
        <Row gap={2} align="start">
          <Icon as={Printer} label="Fax" />
          <Text as="span">{diocese.fax === '' ? '-' : diocese.fax}</Text>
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
