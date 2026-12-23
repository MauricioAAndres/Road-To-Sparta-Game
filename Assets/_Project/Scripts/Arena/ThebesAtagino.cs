using System.Collections;
using System.Collections.Generic;
using Gladiator.Combat;
using Gladiator.UI;
using UnityEngine;

namespace Gladiator.Arena
{
    /// <summary>
    /// The dark way: Atagino, the oligarch who let the Persians in, sends his porter for the Spartan who wants out of the
    /// city. He buys names: those who resist with Ismenias (Hipias and the Cadmea's men) for forty drachmas and a pass with
    /// his own seal, and no Persian at the Electra gate (Eudoro is his: he calls him off); the agora's thief (Glauco) for
    /// thirty. Each name sold takes a man off the streets and his group's work with him, and Pantites hears of it.
    /// Refused, Atagino's door stays shut.
    /// </summary>
    public partial class ThebesMain
    {
        public Fighter Atagino { get; private set; }
        /// <summary>He pays more to the Spartan who fought with the Persians in Boeotia (chapter I): he has heard.</summary>
        int Bonus => Has("ch1_persians") ? 10 : 0;
        public bool Dark => Has("at_names") || Has("at_thief");

        void BuildAtagino()
        {
            if (Porter == null) return;
            Vector3 face = Porter.transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, face);
            var a = Gladiator.Character.CharacterAppearance.Random(new System.Random(7601), false);
            a.Name = "Atagino"; a.Helmet = false; a.Outfit = 1; a.Shirt = 2; a.Beard = 3; a.Fat = 0.6f;
            a.ClothOverride = new Color(0.42f, 0.18f, 0.4f);
            Atagino = CharacterFactory.Create("Atagino", a, Porter.transform.position + side * 3.5f, Quaternion.LookRotation(face), player.TeamId, Gladiator.Character.ArmorSet.Empty);
            if (Atagino != null)
            {
                Atagino.Health.Unkillable = true; Atagino.Harmless = true; Atagino.Spectator = true;
                Portraits.Tag(Atagino, "Aldeano");
            }
        }

        void AtaginoPeople()
        {
            bool day = Thebes.Hour >= 7f && Thebes.Hour < 20f;
            Show(Atagino, day && Has("at_met") && !Has("at_refused"));
        }

        bool AtaginoOffer(Vector3 p, ref string want, ref System.Action act)
        {
            if (Atagino == null || !Atagino.gameObject.activeSelf || Flat(p - Atagino.transform.position) > 2.8f) return false;
            want = "HABLAR CON ATAGINO";
            act = AtaginoMenu;
            return true;
        }

        /// <summary>The porter, when he has no clue to give: his master wants a word (once Ismenias has told the gate).</summary>
        IEnumerator PorterInvite()
        {
            if (Has("at_refused"))
            {
                yield return Say("PORTERO DE ATAGINO", "EL AMO NO QUIERE VERTE. YA HABLASTE CON EL, Y NO TE GUSTO LO QUE OISTE.");
                yield break;
            }
            if (Has("at_met"))
            {
                yield return Say("PORTERO DE ATAGINO", "EL AMO ESTA AHI MISMO, FORASTERO. NO LE HAGAS ESPERAR.");
                yield break;
            }
            yield return Say("PORTERO DE ATAGINO", "ESPERA... TU ERES EL FORASTERO QUE BUSCA SALIR DE LA CIUDAD. EL AMO QUIERE HABLARTE. NO TE MUEVAS DE AQUI.");
            D.Act("m_at_met");
            yield return new WaitForSeconds(0.4f);
            yield return Say("ATAGINO", "ASI QUE ESTE ES EL ESPARTANO DE ISMENIAS. TRANQUILO: SI QUISIERA VERTE COLGADO, YA LO ESTARIAS. HABLEMOS DE NEGOCIOS.");
            if (Has("ch1_persians"))
                yield return Say("ATAGINO", "ME CUENTAN QUE EN BEOCIA PELEASTE AL LADO DE LOS PERSAS. UN HOMBRE PRACTICO. CON LOS HOMBRES PRACTICOS PAGO MEJOR.");
        }

        void AtaginoMenu()
        {
            if (talking) return;
            Atagino.SetFacing(player.transform.position - Atagino.transform.position);
            var m = ChoiceMenu.Ensure();
            var opts = new List<ChoiceMenu.Option>();
            if (!Has("at_names"))
            {
                bool know = Has("res_tablet_on") || Has("res_tablet");
                opts.Add(new ChoiceMenu.Option
                {
                    Label = "DARLE LOS NOMBRES DE LOS QUE RESISTEN  (" + (40 + Bonus) + " DRACMAS)",
                    Blurb = know ? "Hipias y los de la Cadmea. Atagino paga, te da un salvoconducto con su sello, y nadie os molestara en la puerta Electra. Los cogeran esta misma noche."
                                 : "No sabes ningun nombre. Ismenias tiene trabajo para los que quieren ayudar: ahi se aprenden.",
                    Enabled = know,
                    OnChoose = () => StartCoroutine(Sell(true)),
                });
            }
            if (!Has("at_thief"))
            {
                bool know = Has("th_purse_on") || Has("th_purse");
                opts.Add(new ChoiceMenu.Option
                {
                    Label = "DARLE EL NOMBRE DEL LADRON DEL AGORA  (" + (30 + Bonus) + " DRACMAS)",
                    Blurb = know ? "Glauco el Zorro. Cresilas, el que robaron, es cliente de Atagino. La ronda lo cogera manana en el agora."
                                 : "No conoces a los ladrones del agora.",
                    Enabled = know,
                    OnChoose = () => StartCoroutine(Sell(false)),
                });
            }
            if (!Dark) opts.Add(new ChoiceMenu.Option { Label = "NO SOY UN TRAIDOR", Blurb = "Atagino no volvera a recibirte.", OnChoose = () => StartCoroutine(Refuse()) });
            opts.Add(new ChoiceMenu.Option { Label = "LO PENSARE", OnChoose = () => { } });
            m.Open("ATAGINO", opts, null, Dark ? "¿ALGO MAS QUE VENDER, ESPARTANO?" : "EN TEBAS SE COMPRA Y SE VENDE TODO. HASTA LOS NOMBRES. Y YO PAGO BIEN.  (TIENES " + Purse + " DRACMAS)");
        }

        IEnumerator Sell(bool names)
        {
            if (Has("at_refused") || Claimed("at_refused", out _)) { hud?.ShowMessage("ATAGINO YA NO QUIERE TRATOS CON VOSOTROS", 3f); yield break; }
            if (!Claim(names ? "at_names" : "at_thief")) yield break;
            talking = true;
            if (names)
            {
                yield return Say("ATAGINO", "HIPIAS... SIEMPRE LO SOSPECHE. TOMA TUS DRACMAS, Y ESTE SALVOCONDUCTO CON MI SELLO. Y A ESE MUCHACHO DE ISMENIAS LE DIRE QUE SE ESTE QUIETO.");
                if (Taken("at_names")) { TooLate(); yield break; }
                Purse += 40 + Bonus;
                hud?.ShowMessage("ATAGINO TE PAGA " + (40 + Bonus) + " DRACMAS  (TIENES " + Purse + ")", 3.5f);
                hud?.Dialogue?.Hide();
                talking = false;
                D.Act("m_at_names");
                if (!Has("seal")) D.Act("m_seal");
            }
            else
            {
                yield return Say("ATAGINO", "GLAUCO, EL ZORRO. LA RONDA LLEVA UN AÑO DETRAS DE EL. TOMA: LO QUE VALE UN ZORRO.");
                if (Taken("at_thief")) { TooLate(); yield break; }
                Purse += 30 + Bonus;
                hud?.ShowMessage("ATAGINO TE PAGA " + (30 + Bonus) + " DRACMAS  (TIENES " + Purse + ")", 3.5f);
                hud?.Dialogue?.Hide();
                talking = false;
                D.Act("m_at_thief");
            }
        }

        IEnumerator Refuse()
        {
            // (online: too late if a companion has sold, or is selling, a name)
            if (Dark || Claimed("at_names", out _) || Claimed("at_thief", out _)) { hud?.ShowMessage("ATAGINO SE RIE: \"TU COMPAÑERO NO PIENSA LO MISMO\"", 3.5f); yield break; }
            if (!Claim("at_refused")) yield break;
            talking = true;
            yield return Say("ATAGINO", "COMO QUIERAS. TEBAS ES PEQUEÑA, ESPARTANO, Y LAS PUERTAS SON POCAS. QUE TENGAS SUERTE EN LA TUYA.");
            if (Dark || Taken("at_refused") || Claimed("at_names", out _) || Claimed("at_thief", out _)) { TooLate(); yield break; }
            hud?.Dialogue?.Hide();
            talking = false;
            D.Act("m_at_refused");
        }

        /// <summary>A name sold: what changes in the city.</summary>
        void AtaginoDone(string step)
        {
            if (step == "at_names") { hud?.ShowBanner("HAS VENDIDO A LOS QUE RESISTEN", "ESTA NOCHE LA GUARDIA SE LLEVARA A HIPIAS Y A LOS DE LA CADMEA", new Color(0.85f, 0.4f, 0.3f)); D.BannerFor(4.5f); }
            else if (step == "at_thief") { hud?.ShowBanner("HAS VENDIDO A GLAUCO", "LA RONDA LO COGERA EN EL AGORA", new Color(0.85f, 0.4f, 0.3f)); D.BannerFor(4.5f); }
        }

        /// <summary>At the gate, if a name was sold: Pantites has heard.</summary>
        public IEnumerator ExitWords()
        {
            if (!Dark) yield break;
            yield return Say("PANTITES", Has("at_names")
                ? "DICEN QUE ANOCHE SE LLEVARON A HIPIAS Y A LOS DE LA CADMEA... Y QUE ALGUIEN COBRO POR ELLO. NO ME MIRES ASI, ESPARTANO. YA HABLAREMOS LEJOS DE TEBAS."
                : "EN EL AGORA HAN COLGADO UN CARTEL: HAN COGIDO A UN LADRON, EL ZORRO. DICEN QUE ALGUIEN LO VENDIO. ¿SABES TU ALGO DE ESO?");
            hud?.Dialogue?.Hide();
        }
    }
}
