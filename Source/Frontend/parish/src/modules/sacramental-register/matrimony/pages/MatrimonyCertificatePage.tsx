import { ArrowLeft } from '@app/components/icons/fontAwesome'
import { Navigate, useLocation, useNavigate } from 'react-router-dom'
import { errorMessage } from '@app/api/unwrapEnvelope'
import { Alert, Button, Icon, PageSpinner, PrintableDocument } from '@app/components/ui'
import { formatDate } from '@app/utilities/dateFormat'
import { toImageDataUrl } from '@app/utilities/imageData'
import { useMatrimonyCertificate } from '../hooks/useMatrimonies'
import { matrimonyIdFromState, matrimonyIssuedText, matrimonyLetterhead, matrimonyOptionalDate, matrimonyRegisterReference, matrimonySpouseFullName } from '../utils/matrimonyUtils'

const PAGE_TITLE = 'Matrimony Certificate'

/**
 * The matrimony certificate (`/matrimony-certificate`, the id in `location.state`; legacy "View Certificate", the RDLC marriage certificate): the parish
 * letterhead with its logo, the groom and the bride with their parents, the marriage, the witnesses and the signature line of the parish priest, printed by the
 * browser (decision P29). Nothing is stored; the API reads the entry with the scope of the register, so a parishioner prints the own family's certificates only.
 */
export default function MatrimonyCertificatePage() {
  //#region Hooks
  const navigate = useNavigate()
  const location = useLocation()
  const id = matrimonyIdFromState(location.state)
  const certificate = useMatrimonyCertificate(id)
  //#endregion

  //#region Render
  if (id === undefined) return <Navigate to="/matrimony" replace />
  if (certificate.isLoading) return <PageSpinner />
  if (certificate.error || !certificate.data) return <Alert tone="danger" title={PAGE_TITLE}>{errorMessage(certificate.error)}</Alert>

  const { entry, parish, issuedOn } = certificate.data

  return (
    <PrintableDocument
      id="docMatrimonyCertificate"
      printButtonId="btnPrintCertificate"
      actions={<Button id="btnBackToMatrimonies" variant="outline" startIcon={<Icon as={ArrowLeft} />} onClick={() => { void navigate('/matrimony') }}>Back</Button>}
      title="Certificate Of Marriage"
      letterhead={matrimonyLetterhead(certificate.data)}
      logoSrc={toImageDataUrl(parish.logo, parish.logoContentType)}
      logoAlt={parish.parishName}
      intro="This is to certify that, according to the matrimony register of this parish, the persons named below were united in the Sacrament of Matrimony."
      fields={[
        { id: 'txtCertificateGroom', label: 'Bridegroom', value: matrimonySpouseFullName(entry, 'groom') },
        { id: 'txtCertificateGroomBirth', label: 'Date Of Birth Of The Bridegroom', value: matrimonyOptionalDate(entry.groomDateOfBirth) },
        { id: 'txtCertificateGroomFather', label: 'Father Of The Bridegroom', value: entry.groomFatherName },
        { id: 'txtCertificateGroomMother', label: 'Mother Of The Bridegroom', value: entry.groomMotherName },
        { id: 'txtCertificateBride', label: 'Bride', value: matrimonySpouseFullName(entry, 'bride') },
        { id: 'txtCertificateBrideBirth', label: 'Date Of Birth Of The Bride', value: matrimonyOptionalDate(entry.brideDateOfBirth) },
        { id: 'txtCertificateBrideFather', label: 'Father Of The Bride', value: entry.brideFatherName },
        { id: 'txtCertificateBrideMother', label: 'Mother Of The Bride', value: entry.brideMotherName },
        { id: 'txtCertificateMarriageDate', label: 'Date Of Marriage', value: formatDate(entry.marriageDate) },
        { id: 'txtCertificatePlace', label: 'Place Of Marriage', value: entry.place },
        { id: 'txtCertificateMinister', label: 'Minister', value: entry.ministerName },
        { id: 'txtCertificateFirstWitness', label: 'Witness 1', value: entry.firstWitnessName },
        { id: 'txtCertificateSecondWitness', label: 'Witness 2', value: entry.secondWitnessName },
        { id: 'txtCertificateCode', label: 'Matrimony Code', value: entry.code },
        { id: 'txtCertificateRegister', label: 'Register', value: matrimonyRegisterReference(entry) },
      ]}
      notes={entry.notations}
      notesLabel="Notations"
      issued={matrimonyIssuedText(issuedOn)}
      signatures={[{ id: 'txtSignaturePastor', label: 'Parish Priest', name: parish.pastorName ?? undefined, imageSrc: toImageDataUrl(parish.pastorSignature, parish.pastorSignatureContentType), imageAlt: 'Parish Priest Signature' }, { id: 'txtSignatureSeal', label: 'Parish Seal' }]}
    />
  )
  //#endregion
}
