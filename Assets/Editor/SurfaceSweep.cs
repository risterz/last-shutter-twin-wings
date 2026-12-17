using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using Unity.Collections;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace LastShutter.EditorTools
{
    // Graphics proof only. The actual player, materials, URP light and lens
    // are held constant. Only the photographed Cinema meshes are restored
    // from the byte-pinned pre-fix C# batches for the native A/B frames.
    public static partial class FullMallSmoke
    {
        const int SweepW=1280, SweepH=626;
        const float PanelX=-30f;
        static readonly Vector3 CinemaEyeFeet=new Vector3(-26.217f,0,19.226f);
        static readonly Vector2[] CinemaSweep = {
            new Vector2(-95f,-7.39f), new Vector2(-87f,-7.39f),
            new Vector2(-77.78f,-5.14f), new Vector2(-74f,-5.7f),
            new Vector2(-68f,-9.4f), new Vector2(-77f,1.5f),
            new Vector2(-81f,-15f)
        };
        static bool surfaceSweepDone;
        static string SurfacePacketName(int n) => n==0?"Mineral cladding":"Manganese frame";
        static string SurfacePacket(int n)
        {
            if(n==0) return
                "H4sIAAAAAAACA5WYy3MUVRTGWwWNYNT4aIOCb/GtaHgoKExHiRAVcHj4ioKovB+DbwcXKYoNVbOeqriwdDFVqVnNImxcxLSrWWaRZRb8CfMfwPf1"
                + "PU3f28z0PZ2qX51D8gv55va5J48/giD4N+Dbiv+DYLESBKPjyT+D6f+k7ghuvvF9rTgI5uPM/zvy+7vAtQWd31hwfV8e+sxzf8z3HDv2V+R+PO/P"
                + "LZie/mJF51+qpHn8fsPyNXkaksf4f878Y/s75HVPGxK/kvmLFZ3PPOb1+v05y9fkmatk55n66bMyn5S5ZDK2z1/nZ/mPJ+dZ5E/Edn6dn52/eV72"
                + "M3Jf+/XrOyP7/HV+Nj8z5vUW+Lsje350fr95Tj/n1nk2mYw/c/P5Fvn8Gnb+Ir/h+P48DSuPPW+D7jvv42TsPl+fPxGn5+n3G47vz9OQPF3l/qnL"
                + "vHWV+6cu81xT+qHla/KEkqemvO9hlPmafRLKPHeVft3yNXnqUXaeZfZPt+T+6ZbcP92S+8d+Xpr9Y8+DZv/U4nL7x+TR75+ucv/UY5Opq9w/9Pk1"
                + "ako/dHx/ntDKo7nvvI/ZfffvE/p8xjWlHzq+P08oefjzmOa+t2TezM9vOp/z0FPun6bla/I0JU9Ped+bUeZr9klT5tm8Xr/fsnxNnlaUnWeZ/WPn"
                + "0ewf4+v3j8mj3z+9kvunV3L/9Erun17J/ZOf50H3vSX33fj+fdKSfdJT7p+m4/vzNK08mvvecu67f5+0ZJ/0lPun6fj+PE3JMypztOS57/Py+85o"
                + "bH6/0/ichyGl37Z8TZ625En9Zc99b1cyn3k0PvOMKv15y9fkma9k55n6Bfd9+krsnr/Gt/MvefzLsZtf49vnv1R43+FH7vlrfHt+lj3+lcidH43f"
                + "b54H3XfMc5IpPw9FPr/GkNJv5/wlhZ/msedt0H1P8vS570U+n/GQ0m/n/GWFzzydxB8bGx4vvu9T8v92kvPR+ZyHWaVftXxNnqrkSf2R8eL7Xo0y"
                + "n3k0PvN0lP6U5WvyTEXZeaZ+0X2/mjt/jW/nH/b4ndjNr/Ht80/8gvveyZ2/xrfnZ8TjX43c+dH4/eZ50H3HPCeZ8vNQ5PNrzCr9as4fVvhpHnve"
                + "Bt33JE+f+17k051V+tWcP6LwzUzfBm6Xj7DewZ9KwUpwp/Ssd/G7F7gbrJKedTW4BwyDe6VnvY9/3QMj4AHpWR8ED4GHQSg96yP8bgTWgEelZ30M"
                + "rAXrwOPSsz4BngRPgaelZ30GPAueA+ulZ30evABeBC9Jz/oyeAW8Cl6TnvV1sAG8Ad6UnnUMbASbwGbpWbeAt8DbYKv0rNvAO+BdsF16Vj4Q/hDE"
                + "izAuPet74H2wE0xIz/oB2AV2g0npWT8EH4GPwR7pWfeCfeATUJWedT84AA6CQ9Kzfgo+A5+DL6Rn/RJMga/A19KzHgZHwDfgqPSs34LvwPf8vUx6"
                + "1uPgBDgJTknPehqcAWfBOelZz/OvReAC+EF61h/BT+Bn8Iv0rL+C38DvoC4960VwA7I59OkwGgAA";
            return
                "H4sIAAAAAAACA5WdB5iU1RWGV8GCYi/Ye0NBbIAVdtbee0fsva29K8auUSOWRBQLWGKCisbELszaFkUhNqKigqixu8KuZdGQ79v/nJlzZ+b+90ye"
                + "5805T/5X5/z3nnvnXspmWPeGhvHzNuA/ixb53+2/jyw0yH/mzLlkXEPDsMENpf8MG6ceY/+hzwzy+PQaGqaN9/mZx+irJ/M09px7lPUHZ07DsIwu"
                + "v1F9fo7Hz+rJ3iPtL1pQ31fPogUdz7Lf5ZResuwOG4fnwfh7fFv/rK7xjPt4XrT1e3w7/tl82Tkq/WNd716eT9sP+b7tn4Wy9436fG77x+PX7mf9"
                + "Z6r7OXMyv/zPx/3MsfXn+dPGWz9dz7TxWk/Ybzpn1fVkPWTnN9/P5jgbz7Q/bbz10/VMG5/V01q1/0iPVfit0m+tVftPzM/6odnpN5d8Xz3NUk9z"
                + "1XrXHgvXTHNB/cr9JOZn9bQ6/daS76untaDjWd/+01rn/tNa5/7TWuf+Y+fLs//YfvDsP83F+vafrB7//tPq3H9aZf9pde4/rbL/NDv95sBP19Nc"
                + "qse33luLdr2n95NW2X+anX5z4KfraZZ6urf41nvmMfr2k8xraGhz7j9tRfV99bRJ/7c513tbQX3fftIm/Zy9R9rv3qS+r57uTTqe9e0/th7P/pP5"
                + "/v0nq8e//7TVuf+01bn/tNW5/7TVuf9U9nNsvXdvyZzMT+8n3Vsyp825/7QVrZ+up62o9fjWe/cWu97T+0n3lmyO25z7T1vR+ul62rr2nymjXy0+"
                + "cMcejb/1zl/v6jGud9Uwl09vr6eaXb56jJ561NN45Yl35a53eAX1+Tken56+R8qHV/I99dDX8Sz78fWO58H4e3xb/++98/cTPC/a+j2+Hf9svuLr"
                + "nc/t+Ht82z9XZO8b9fnc9o/Hr93Ptdc7PTrqX1Ga37hPJ6w/7tOzfqoeelpP2G+11zs99kQ4v/k+51jHM+XTs36qHnqsZ/r5TxaX6T5g8JOz7sxd"
                + "7+ox/vZQ70aPT6/3kDEuXz1GTz3qDbnxfpevHqOnHvXuax7h8tVj9NSj3pTRN7t89Rg99ai38hVXu3z1GD31qKf9fP4t99b1/eXx7f6T8iu/vzy+"
                + "3T+7vzeqru8vj2/3/5Rf+f3l8e33V+bHvy/wPBh/j2/rv6BrPOM+ngffXx7fjn82X/HvCz634+/xbf90ey//PMzntn88fu1+jn8f0VG/23ujkj6d"
                + "sP787yPrp+qhp/WE/Rb/PmJPhPOb73OOdTxTPj3rp+qhx3r0e2DHnqNz1wu8Aj39nvH49PR7LOXDK/meeujT0++BlA+v5HvqoU9Pv8dSPryS76mH"
                + "Pj39Hkj58Eq+px769PR7LOXDK/meeujTa+loLo5Z4YTGNybm33fUY2xomOzy6W21wCIuXz1GTz3qDZK48cb53xfwCurzczw+vRflPVI+vJLvqYe+"
                + "jmfZj39f4Hkw/h6fXjhfcR/PS355/PN9O/7iR78v+NyOv8enF85X3M+eT67oh3y/dj/X/r6gR6elqh/iPp2tqvqttk/P+ql66Gk9Yb/V/r6QeorV"
                + "6z3uc46r12NtX+op+al65H3x/XVq8dJbt2787rc7c3+/Wz3GXQZe6vLpTRm9qMtXj9FTj3oaz/hyZO7vd8MrqM/P8fj09D1SPryS76mHvo5n2Q/W"
                + "u917x+F5MP4e39b/fdd4xn08L9r6Pb4d/2y+uuZoWMV+1fXufG7H3+Pb/jn9y5G5Pp/b/vH4Nfp5WGy906Ojfvbvz/fphPXHfXrWT9VDT+sJ+632"
                + "eqfHngjnN9/nHOt4pnx61k/VQ4/1qL9Et9F1rV+Pb/s/5VeuX49v1+/1vUbVtX96fNv/Kb9y//T4dv1mfvz7ms/t+Ht8W//iXeMZ9/nc1u/x7fhn"
                + "8xU/L+F5MP4e3/bPDb3yz3t4HuyfHr92P5fWe1U/syb1b+g1KunzM8L64z772fqpeuhrPWG/ldZ7VT10wvnN9+noeKZ81mP9VD306Uw/v81131GP"
                + "0XOfUm+lK151+eoxeupRb2WJqfsOvIL6nvsUfXqfynukfHgl31MPfR3Peu5f04N60vevcL7S96+wH9L3r5WD+Urfv1YO+iF9/wrnK33/Cvshff+q"
                + "7Ofsu676+5oenekV/ZDn01mpot9iPj3rp+qhp/XYfsu+66L1FCvXe57POa5cjzFf6in5qXrkfYtLPvJD1X2n1npXj7HyPhXz6X2zZ6vLV4/RU496"
                + "30q0951a6x1eQf3K+1TMp7eUvEfKh1fyPfXQ1/Gs5/61ZFBP+v6lvvf+pfV471/fBvOVvn99G/RD+v6lvvf+pfV4718V/Ry979Cjo37qPkWPzjdB"
                + "/XGfnvVT9dDTejz3HXrsiXB+833Osa6zlE/P+ql66LEenS973/GsX49v12/Kr1y/Ht+uX3vf8eyfHt/unym/cv/0+Hb9eu9f3wb1pO9f6nvvX1qP"
                + "9/61ZDBf6fvXkkE/pO9f6nvvX1qP9/5V3c+17zvsZ9akfuo+RZ+fsVRQf9xnP1s/VQ99rcdz32E9dML5zffp6HpM+azH+ql66GdO95YZ91/W2Pbg"
                + "4k2pP8/8KTzGzycPd/mfwePf8/D508ar76tn2visnsxv/71XU/6fN57WqD7r8fhZPdn7pv3uTer76unepONZ9uPrBc+D8ff4tv5sPOM+nrfY+j2+"
                + "HX/xo/sVn9vx9/i2f+R9c/68dK8m2z8ev3Y/x/88c+ZU9kPen5emU9lveX+fq+yn65k2XusJ+y3+55nZE9XrPe5zjqvXY/zvc1k/XU/X+5bqGbHs"
                + "PYV69h+Pz374fPL/ih6fnvqeeuixHvWnHLlE7nqHV1Cf9Xh8u35TfuX+4/Ht/pP58fWO58H4e3xbfzaecR/Pi7Z+j2/HX/zoeudzO/4e3/aPvG/U"
                + "53PbPx6/dj/H95PMqeyHuE+nut9q+/Ssn6qHntYT9lt8P2FPVK/3uM85rl6PtX2pp1i9HuM+6/ntoRuLjYd9vsVTK03IXe/0BsNjfOHuDwZ5fHrb"
                + "XHeDy1eP0VMPPdaj/g7T38y9r8ErqM/P8fj09D1SPryS76mHvo5n2Y+vdzwPxt/j2/qf7hrPuI/nRVu/x7fjn81XfL3zuR1/j2/7Z/vsfaM+n9v+"
                + "8fi1+7n2eqdHR/3tS/Mb9+mE9cd9etZP1UNP6wn7rfZ6p8eeCOc33+cc63imfHrWT9VDj/WMWeFs13qnx/li9Own6m3xyRkuXz1GTz30WM+W4qfW"
                + "O7yC+p79hD69h+U9Uj68ku+ph76OZz37z5ignvT+o753/9F6vPvPlsF8pfefLYN+SO8/6nv3H63Hu/9U93Pt9U6Pjvqp/YQenS2C+uM+Peun6qGn"
                + "9XjWOz273lP7CT3Osa7HlE/P+ql66LGe3kOGF+/64cFBx3zRmvj7VpnHuPkTrS6f3vTzT3H56jF66lHvU4kjlp2U+P3uUwrq83M8Pj19j5QPr+R7"
                + "6qGv46l++fcqa913JgXj7/Ft/cdiPPN8PC/a+j2+Hf9jMj+63vncjr/Hp6f+7dn7Rn0+V5+f4/Fr93PszxMOL9JR//bS/MZ9OtNN/Xk+Peun6qGn"
                + "9YT9FvvzhMOL7Ak7vymfc6zrLOXTs36qHnqsp3z/6qjz/tVR5/2ro877V0ed96/OOu9fnXXevzrrvH911nn/6kycZzor7l9pP7x/dSTOMx0V96+0"
                + "H96/OhLnmY6K+1faD+9fnYnzTGfF/Svt1+7nvPtXh7l/dTruX52FsP7U/auzUL1e8u5fHYXqfsu7f3UWw/lN3b86zP2rw3H/6ihWr8e8+1enuX91"
                + "1Hn/6qjz/tVR5/2ro877V2ed96/OOu9fnXXevzrrvH/59p8xQT3p/ad8//LtP+XzuW//2TKYr/T+s2XQD+n9p3z/8u0/5fuXb/+p7ue8+1eHuX91"
                + "Ou5fneb+1em4f3UWqtdL3v2rozCmqt/y7l+dxXB+U/evDnP/6nDcvzrM/avTcf/qNPev9jrvX+113r/a67x/tdd5/5pd5/1rdp33r9l13r9m13n/"
                + "mp24T82uuH+l/fD+1Z64T7VX3L/Sfnj/ak/cp9or7l9pP7x/zU7cp2ZX3L/Sfu1+zrt/tZv712zH/Wu2uX/Ndty/Zheq10ve/au9UN1vefev2UU7"
                + "v+n7V7u5f7U77l/t5v4123H/ml086Kivuvar3kPyzxv0+H3ByP3Z49Mbte2XLl89Rk899FiP+lNG55834BXU5+d4fHr6HikfXsn31ENfx7Ps5/x+"
                + "+ujOYPw9vq0/G8+4j+dFW7/Ht+MvfnS987kdf49v+0feN/776aM7C7Z/PH7tfq693unRqe6HuE+nut9q+/Ssn6qHntYT9lvt9S711FjvcZ9zXL0e"
                + "a/tST7F6PcZ91jP0mSmu9U6P88Xo2U/Ue+CO91y+eoyeeuixHvVT6x1eQX3PfkKfnr5HyodX8j310NfxrGf/CetJ7z/hfKX3n7Af0vtPOF/p/Sfs"
                + "h/T+E85Xev8J+yG9/1T3c+31To9OdT/EfTrV/Vbbp2f9VD30tB7Pepd6aqz3uM85rl6PtX2pp1i9HuM+6xly4zdd56Upq3ckfh5g5jHyfOjx6d3X"
                + "/I7LV4/RU496GntP7Uz8PKh3Cup33TMcPj19j5QPr+R76qGv41n2c9b71M5g/D2+rT8bz5z9avWOoq3f49vxFz++3vHcjr/Ht/0j7xvfr/Dc9o/H"
                + "r93Ptdc7PTrV/RD36VT3W22fnvVT9dDTesJ+q73epZ4a6z3uc46r12NtX+opVq/HuM96btt6ma6fF93/47dzf16EeoxTRrcN8vj0TnxuPpevHqOn"
                + "HvVOkPj6qlNzf14HvIL6/ByPT+9WeY+UD6/ke+qhr+Opft6vt+B5MP4en576AzCeeT6el3w+9Ph2/PtnfnS963yeYPoh5dNT/7XsfaM+n6vP/9Xj"
                + "1+rn2N83p0dHff3n83w6J5r683x61k/VQ0/rsf0W+/vm9NgTdn5TPudY11nKp2f9VD30WM8DdyxbvOSEsY19N3o7OG+Eczds3P3wLoZH/6CjJrn8"
                + "A+EddNS8Lv9AeOp76qHPetR/+42pwXlD3ru0ZuAX1Gc9Hp/16PumfLxvyffUQ1/Hs+xXnzdk7x331htTg/H3+Lb+bDzjfp+N3i7a+j2+HX/xq9a7"
                + "7r3wg/H3+LZ/5H2jPt63YPvH4+t4Hhz0Z/bP1Opn1qR+eX7jPj+D9Xh89rP1U/XQ13rCfsvmLFJPjfUe9znH1euxti/1FKvXY9xnPa+vOrZrv9pt"
                + "tYWa8s4b6jFyf/b42ffugy5fPUZPPer1l7jMNos15Z034BXU5+d4/Ox7a6zLh1fyPfXQ1/FUP++8gectdvw9fnZOyvxdMZ55Pp6XfD70+Hb8d8v8"
                + "6HlD57O/6YeUn50DMn/Z7H2jPp+rz//V49fq59h5gx4d9fWfz/PpDDD15/n0rJ+qh57WY/stdt6gx56w85vyOce6zlI+Peun6qHHet5+Y2zXfrXT"
                + "xJ5NeeeNt+Bd3LWvje36PvL4B3bt4w+6/D7w1PfUQ//irn0581cYsVhT3nkDfkF91uPxD+z63hrr8vG+Jd9TD30dz7IfP28sP2KxFjv+Ht/Wv2PX"
                + "eMb9HSb2bLH1e3w7/tl8xc8b/PfZ8ff4tn9WzN436nM8bP94fB3Pg4P+rH3eYD+zJvVXLM1v3OdnsB6Pz362fqoe+lpP2G+1zxushz0Rzm++zznW"
                + "8Uz5rMf6qXros56JE0d07Vcjbp+S++u96jE+sv2qjR6f3pw5N7l89Rg99ajX0DBc/BmJ/7+/4QX1s3rSPr03Su+b78Mr+Z566Ot4lv2cv29++4yK"
                + "8U/79ML5yvOnlPzy+Of74fhPyf/77KX5HG7ryfXphfOV588o+WY8c/3a/Vz713vp0ZlY1Q95/oxCuf/zfXqhP8XhZ/WE/Vb713ulnmL1es/zpxSr"
                + "12NtX+ox/gyHP6M46Nrxxb6P92086LMfc9c7vT7wGJ9a6WiX/yS8F8+62+XTU99TDz3W0yL+tEkzc9c7vIL6rMfjs56t5H1TPryS76mHvo5n2Y//"
                + "vEE8D8bf47Me9Q/uGs+4j+cln/V4fDv+2XzFf94gn9vx9/isR/1PsveN+nyuPuvx+DqeT5f7c1jsvkOPjvrZvz/fp8M+9fj0rJ+qh57WY/stdt+h"
                + "x54I5zff5xzrekz59Kyfqoce69H5GvDxrLrWr8e36zflV65fj2/X79iZM+vaPz2+3T9TfuX+6fHt+s38+Pc1n9vx9/h2/fbvGs9hOb/fNCtYvx7f"
                + "jn82X8Nyfr9sVjD+Ht/un4/NnJnr43mwf3p8Hc+nTX+a9V7Vz6xJ/cdmzkz6/IytZL9K+exn66fqoa/12H4z672qHjrh/Ob7dHQ9pnzWY/1UPfTp"
                + "fLXWPcVNho5qLL6W/+dt1GOcM2eSy6e39Pt3u3z1GD31qNdL4s3L/JS7X8ErqM/P8fj0vpb3SPnwSr6nHvo6nmU/vl7wPBh/j09P/fGv5f95Hjwv"
                + "+fwcj2/HP5uv+H7F53b8PT499W/J3jfq87n6/ByPr+PJn/de7rfa9x16dNS/pTS/cZ8O+9Tj07N+qh56Wk/Yb7XvO/TYE+H85vucY11nKZ+e9VP1"
                + "0GM9P+99Y5c/6efPcte7eoycZ49Pb415fb56jJ561FtT4r3bfp673uEV1OfneHx6v+zt8+GVfE899HU8y358veN5MP4en576b3aNZ9zH85LPz/H4"
                + "dvyz+Yqvdz634+/x6ak/KnvfqM/n6vNzPL6OJ9d7ud9qr3d6dNQfVZrfuE+Hferx6Vk/VQ89rSfst9rrnR57IpzffJ9zrOss5dOzfqoeeqxH98OP"
                + "1ninrvOPx7fnn5Rfef7x+Pb799HT36nr/OPx7fkn5Veefzy+Pf9kfny943kw/h7fnn+mrpHv43lw/vH4dvyz+Yqvdz634+/x7fln7On5Pp/b84/H"
                + "t+efcr/FzzN01B97etqno+eZlE/P+ql66Gk9Yb/FzzPsiXB+833Osa6zlE/P+ql66LGeD38d6zpvqMfoOc+oN/8Yn68eo6ce9XpITJ034BXU95xn"
                + "6Het2199PryS76mHvo5nPeefD4N60ucf9b3nH63He/7pEcxX+vzTI+iH9PlHfe/5R+vxnn/4vp7zBj066qfOM/TosE89Pj3rp+qhp/V4zhv02BPh"
                + "/Ob7nGNdZymfnvVT9dDT809j/0ca91u4oSl1nqHHOBfGx+PT4z7n8dVj9NSjXi+Jjf0bmlLnGfX5OR6f3tfyHimf5xn1PfXQ1/Es+/H1juctdvw9"
                + "Pj31918438fzks/P8fh2/LP5iq93Prfj7/HpqT+4f77P5+rzczy+jmdD0J/x8wwd9Qf3T/t09DyT8ulZP1UPPa0n7Lf4eYY9Ec5vvs851nWW8ulZ"
                + "P1VP5jW09Jz7ii4/dd5Qj3GuYH+O+/Q2e+Jyl68eo6ce9TaXmDpvwCuoz8/x+PQWkvdI+fBKvqce+jqeZT//PGPH3+PTU99znlGfn+Px7fh7zjN2"
                + "/D0+PfU95xn1+TkeX8fTc96gR0f91HmGHh32qcenZ/1UPfS0nrDfaq93euyJcH7zfc6xrrOUT8/6qXro2fPPzLcmFOo5/3h8e/5J+ZXnH49vv39f"
                + "WuW1Qj3nH49vzz8pv/L84/Ht+Sfz4+sdz4Px9/j2/PPjW/k/Tx7Pi/b84/Ht+GfzFV/vfG7H3+Pb88/L2ftGfT635x+Pb88/5X6Ln2foqP9yaX7j"
                + "Ph09z6R8etZP1UNP6wn7LX6eYU+E85vvc451naV8etZP1UOP9byy87Ou84Z6jJ7zjHqzfn/G5avH6KlHvXaJqfMGvIL6nvMMfXqvynukfHgl31MP"
                + "fR3Pes4/rwT1pM8/6nvPP1qP9/zTHsxX+vzTHvRD+vyjvvf8o/V4zz98X895gx4d9VPnGXp02Kcen571U/XQ03o85w167IlwfvN9zrGus5RPz/qp"
                + "eujp+Wenns807jxwnuSv59DT/d/jN8h5xuOrx+ipR71eEvsPnSf56znq83M8foOcZzw+zzPqe+qhr+NZ9uPrHc9b7Ph7/AY5zzDuMjDfx/OSz8/x"
                + "+Hb8s/mKr3c+t+Pv8RvkPMO4ydB8P3s+uVSPx6/dz/HzDB31Nxma9uksHdSff56xfqoeelpP2G/x8wx7IpzffJ9zrOss5dOzfqoeeqyn6bCzuvzU"
                + "eUM9xgbHeUa9O1860+Wrx+ipRz2NqfMGvIL6DY7zDH16+h4pH17J99RDX8ez7OefZ+z4e3xbv+c8Y+v3+Hb8PecZO/4e3/aP5zxj+8fj1+7n2uud"
                + "Hh31U+cZenTC+uM+Peun6qGn9YT9Vnu902NPhPOb73OOdTxTPj3rp+qhZ88/8106rlDP+cfj2/NPyq88/3h8+/37/pvjCvWcfzy+Pf+k/Mrzj8e3"
                + "55/Mj693PA/G3+Pb88+8l+b7eF605x+Pb8c/m6/4eudzO/4e355/Pngz38+el88/Hr92P8fPM3TU/+DNtE9n6aD+/POM9VP10NN6wn6Ln2fYE+H8"
                + "5vucY11nKZ+e9VP10GM9j4182XXeUI/Rc55R7+Pdfb56jJ561PtEYuq8Aa+gvuc8Q5/e4yN9PryS76mHvo5nPeefx4J60ucf9b3nH63He/75JJiv"
                + "9Pnnk6Af0ucf9b3nH63He/6p7ufa650eHfVT5xl6dD7e3efTs36qHnpaj+e8QY89Ec5vvs851nWW8ulZP1UPPdbTY8xOxc8nj2h895encn/e4Pzi"
                + "0f9mz3tcPr0+V23g8tcTj76nnvXE0/h8+7O5P29w3as2KKjPz/H49PQ9Uv58Y3Yq+Z566Ot4lv34esfzYPw9Pj313+saz7iP5yWfn+Px7fhn8xVf"
                + "73xux9/j01P/uex9oz6fq8/P8fi1+7n2z9vhvNJR/7nS/MZ9On2C+uM+67Z+qh76Wk/Yb7V/3g7rYU+E85vvc451PaZ81mP9VD30bT3XzDV3Uz37"
                + "j8e3+0/Kr9x/PL7t/4su6dZUz/7j8e3+k/Ir9x+Pb/efzI+vdzxvsePv8e3+k41n3MfzFrv/eHw7/uJH1zuf2/H3+Hb/kfeN+nxu9x+PX7uf4/sJ"
                + "nR5V/RD36fSp6rf4fmL9VD30tZ6w3+L7CXuier3Hfc5x9XqM7yfWT9Uj79sy8ocHXOeNO8Wj7znP3Cne+h/d7vL7ikffU09f8fpJTJ038O8tqO85"
                + "z9Cnd5e8R8rHuJR8Tz30dTzrOf+MDOpJn3/U955/tB7v+adfMF/p80+/oB/S5x/1vecfrcd7/qnu59rrnf1MR/3UeYY+nfWD+uM++9n6qXroaz2e"
                + "8wbrYU+E85vvc451PaZ81mP9VD30bT2p80bl/uPx7f6T8iv3H49v+z913qjcfzy+3X9SfuX+4/Ht/uM9/4wM6kmff8L5Sp9/wn5In3/6BfOVPv/0"
                + "C/ohff4J5yt9/gn7IX3+qe7n+H5CZ2RVP8R9OutX9Vt8P7F+qh76Wo/nvCH1tFSv97jPOa5ej/H9xPqpeuR9WwZe86XrvDFAPPqe88wA8VrP/tDl"
                + "vyoefU89r4o3QWLqvIF/b0F9z3mGPr1N5T1SPsal5Hvqoa/jWc/5Z2BQT/r8o773/KP1eM8/E4L5Sp9/JgT9kD7/qO89/2g93vNPdT/XXu/sZzrq"
                + "p84z9Om0BvXHffaz9VP10Nd6POcN1sOeCOc33+cc63pM+azH+ql66Nt6UueNyv3H49v9J+VX7j8e3/Z/6rxRuf94fLv/pPzK/cfj2/3He/4ZGNST"
                + "Pv+E85U+/4T9kD7/TAjmK33+mRD0Q/r8E85X+vwT9kP6/FPdz/H9hM7Aqn6I+3Raq/otvp9YP1UPfa3Hc96Qelqq13vc5xxXr8f4fmL9VD3yvl3/"
                + "HypzgbnlCWM30B3MA+aVnHE+MD/oARaQnHFB0BMsBBaWnHERsChYDCwuOeMSYEmwFFhacsZeYBmwLFhOcsblwQpgRbCS5Iwrg1XAqmA1yRlXB2uA"
                + "NcFakjOuDdYBvcG6kjOuB/qAvmB9yRn7gQ3AhmAjyRk3BpuA/mCA5IwDwaZgM7C55IxbgC3BVmCQ5IyckEbAL4omyRm3BtuAbcF2kjNuD3YAO4Kd"
                + "JGfcGewCdgW7Sc64O9gD7An2kpxxb7AP2BfsJznj/uAAcCA4SHLGg8EQcAgYKjnjoeAwcDg4QnLGI8FR4GhwjOSMx4LjwPHgBMkZTwQngZPBKZIz"
                + "ngqawWngdMkZzwBngrPA2ZIzngPOBeeB8yVnvABcCC4CF0vOeIlsqpeCP0jOeBm4HFwBrpSc8SpwNbgGXCs543Xgj+B6cIPkjDeCP4GbwHDJGW8G"
                + "t4BbwW2SM/4Z/AXcDkZIzngHuBOMBHdJzng3uAfcC0ZJzjga3AfuBw9Izvgg+Ct4CPxNcsa/gzHgYfCI5IyPgrHgMfC45Iz/AE+Af4J/Sc74JHgK"
                + "PA2ekZzxWfAceB68IDkjN6bxgD+wvkVyxhfBS+Bl8IrkjK+CVjABvCY54+tgIngDvCk54yQwGfwbvCU549vgHfAueE9yxingP+B98IHkjB+CqeAj"
                + "8LHkjJ+AaWA6+FRyxhngM/A5+EJyxv+CL8FX4GvJGb8B34LvwPeSM/4A2sCPYKbkjLNAO+gAP0nO+DP4BfwKOiVnnA1+A7+D/0nOOEc2/7nA3HNl"
                + "OWM30B3MA+aVnHE+MD/oARaQnHFB0BMsBBaWnHERsChYDCwuOeMSYEmwFFhacsZeYBmwLFhOcsblwQpgRbCS5Iwrg1XAqmA1yRlXB2uANcFakjOu"
                + "DdYBvcG6kjOuB/qAvmB9yRn7gQ3AhmAjyRk3BpuA/mCA5IwDwaZgM7C55IxbgC3BVmCQ5IyDQSMogCbJGbcG24BtwXaSM24PdgA7gp0kZ9wZ7AJ2"
                + "BbtJzrg72APsCfaSnHFvsA/YF+wnOeP+4ABwIDhIcsaDwRBwCBgqOeOh4DBwODhCcsYjwVHgaHCM5IzHguPA8eAEyRlPBCeBk8EpkjOeCprBaeB0"
                + "yRnPAGeCs8DZkjOeA84F54HzJWe8AFwILgIXS854CRgGLgV/kJzxMnA5uAJcKTnjVeBqcA24VnLG68AfwfXgBskZbwR/AjeB4ZIz3gxuAbeC2yRn"
                + "/DP4C7gdjJCc8Q5wJxgJ7pKc8W5wD7gXjJKccTS4D9wPHpCc8UHwV/AQ+JvkjH8HY8DD4BHJGR8FY8Fj4HHJGf8BngD/BP+SnPFJ8BR4GjwjOeOz"
                + "4DnwPHhBcsZxYDwoghbJGV8EL4GXwSuSM74KWsEE8JrkjK+DieAN8KbkjJPAZPBv8JbkjG+Dd8C74D3JGaeA/4D3wQeSM34IpoKPwMeSM34CpoHp"
                + "4FPJGWeAz8Dn4AvJGf8LvgRfga8lZ/wGfAu+A99LzvgDaAM/gpmSM84C7aAD/CQ548/gF/Ar6JSccTb4DfwO/ic54xw5+M8F5p47yxm7ge5gHjCv"
                + "5IzzgflBD7CA5IwLgp5gIbCw5IyLgEXBYmBxyRmXAEuCpcDSkjP2AsuAZcFykjMuD1YAK4KVJGdcGawCVgWrSc64OlgDrAnWkpxxbbAO6A3WlZxx"
                + "PdAH9AXrS87YD2wANgQbSc64MdgE9AcDJGccCDYFm4HNJWfcAmwJtgKDJGccDBpBATRJzrg12AZsC7aTnHF7sAPYEewkOePOYBewK9hNcsbdwR5g"
                + "T7CX5Ix7g33AvmA/yRn3BweAA8FBkjMeDIaAQ8BQyRkPBYeBw8ERkjMeCY4CR4NjJGc8FhwHjgcnSM54IjgJnAxOkZzxVNAMTgOnS854BjgTnAXO"
                + "lpzxHHAuOA+cLznjBeBCcBG4WHLGS8AwcCn4g+SMl4HLwRXgSskZrwJXg2vAtZIzXgf+CK4HN0jOeCP4E7gJDJec8WZwC7gV3CY545/BX8DtYITk"
                + "jHeAO8FIcJfkjHeDe8C9YJTkjKPBfeB+8IDkjA+Cv4KHwN8kZ/w7GAMeBo9IzvgoGAseA49LzvgP8AT4J/iX5IxPgqfA0+AZyRmfBc+B58ELkjOO"
                + "A+NBEbRIzvgieAm8DF6RnPFV0AomgNckZ3wdTARvgDclZ5wEJoN/g7ckZ3wbvAPeBe9JzjgF/Ae8Dz6QnPFDMBV8BD6WnPETMA1MB59KzjgDfAY+"
                + "B19Izvhf8CX4CnwtOeM34FvwHfhecsYfQBv4EcyUnHEWaAcd4CfJGX8Gv4BfQafkjLPBb+B38D/JGefIL/bMBebuluWM3UB3MA+YV3LG+cD8oAdY"
                + "QHLGBUFPsBBYWHLGRcCiYDGwuOSMS4AlwVJgackZe4FlwLJgOckZlwcrgBXBSpIzrgxWAauC1SRnXB2sAdYEa0nOuDZYB/QG60rOuB7oA/qC9SVn"
                + "7Ac2ABuCjSRn3BhsAvqDAZIzDgSbgs3A5pIzbgG2BFuBQZIzDgaNoACaJGfcGmwDtgXbSc64PdgB7Ah2kpxxZ7AL2BXsJjnj7mAPsCfYS3LGvcE+"
                + "YF+wn+SM+4MDwIHgIMkZDwZDwCFgqOSMh4LDwOHgCMkZjwRHgaPBMZIzHguOA8eDEyRnPBGcBE4Gp0jOeCpoBqeB0yVnPAOcCc4CZ0vOeA44F5wH"
                + "zpec8QJwIbgIXCw54yVgGLgU/EFyxsvA5eAKcKXkjFeBq8E14FrJGa8DfwTXgxskZ7wR/AncBIZLzngzuAXcCm6TnPHP4C/gdjBCcsY7wJ1gJLhL"
                + "csa7wT3gXjBKcsbR4D5wP3hAcsYHwV/BQ+BvkjP+HYwBD4NHJGd8FIwFj4HHJWf8B3gC/BP8S3LGJ8FT4GnwjOSMz4LnwPPgBckZx4HxoAhaJGd8"
                + "EbwEXgavSM74KmgFE8BrkjO+DiaCN8CbkjNOApPBv8FbkjO+Dd4B74L3JGecAv4D3gcfSM74IZgKPgIfS874CZgGpoNPJWecAT4Dn4MvJGf8L/gS"
                + "fAW+lpzxG/At+A58LznjD6AN/AhmSs44C7SDDvCT5Iw/g1/Ar6BTcsbZ4DfwO/if5Ixz5Bf65wJzd89yxm6gO5gHzCs543xgftADLCA544KgJ1gI"
                + "LCw54yJgUbAYWFxyxiXAkmApsLTkjL3AMmBZsJzkjMuDFcCKYCXJGVcGq4BVwWqSM64O1gBrgrUkZ1wbrAN6g3UlZ1wP9AF9wfqSM/YDG4ANwUaS"
                + "M24MNgH9wQDJGQeCTcFmYHPJGbcAW4KtwCDJGQeDRlAATZIzbg22AduC7SRn3B7sAHYEO0nOuDPYBewKdpOccXewB9gT7CU5495gH7Av2E9yxv3B"
                + "AeBAcJDkjAeDIeAQMFRyxkPBYeBwcITkjEeCo8DR4BjJGY8Fx4HjwQmSM54ITgIng1MkZzwVNIPTwOmSM54BzgRngbMlZzwHnAvOA+dLzngBuBBc"
                + "BC6WnPES8H+v1buzCPMAAA==";
        }
        static Mesh SurfaceOldMesh(int n)
        {
            using var compressed=new MemoryStream(Convert.FromBase64String(SurfacePacket(n)));
            using var raw=new GZipStream(compressed,CompressionMode.Decompress);
            using var reader=new BinaryReader(raw);
            int vertices=reader.ReadInt32(), indices=reader.ReadInt32();
            Need(vertices>0 && vertices<16384 && indices>0 && indices%3==0 && indices<32768,
                "Invalid frozen Cinema control mesh.");
            var points=new Vector3[vertices];
            var normals=new Vector3[vertices];
            var tans=new Vector4[vertices];
            var uv=new Vector2[vertices];
            var tris=new int[indices];
            for(int i=0;i<vertices;i++)
            {
                points[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                normals[i]=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                tans[i]=new Vector4(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
                uv[i]=new Vector2(reader.ReadSingle(),reader.ReadSingle());
            }
            for(int j=0;j<indices;j++)
            {
                tris[j]=reader.ReadInt32();
                Need(tris[j]>=0 && tris[j]<vertices,"Invalid frozen Cinema triangle.");
            }
            Need(raw.ReadByte()==-1,"Unexpected appended control geometry.");
            var mesh=new Mesh{name=SurfacePacketName(n)+" | pinned before"};
            mesh.vertices=points; mesh.normals=normals; mesh.tangents=tans; mesh.uv=uv; mesh.triangles=tris;
            mesh.RecalculateBounds();
            return mesh;
        }
        static MeshFilter SurfaceBatch(Transform root,string exact)
        {
            var found=Array.FindAll(root.GetComponentsInChildren<MeshFilter>(true),
                f=>f.name==exact && f.transform.parent.name=="03 / Cinema Walk" && f.sharedMesh);
            Need(found.Length==1,"Missing or duplicate exact Cinema batch "+exact);
            var draw=found[0].GetComponent<MeshRenderer>();
            Need(draw && draw.enabled && draw.gameObject.activeInHierarchy && draw.sharedMaterial &&
                draw.sharedMaterial.shader.isSupported && !draw.forceRenderingOff,"Invalid live Cinema renderer "+exact);
            return found[0];
        }
        static List<Vector3> SurfaceXTriangles(MeshFilter owner,Mesh mesh)
        {
            // The authored mall buffers are intentionally uploaded read-only to
            // save player RAM. Only this Editor QA reads back their real data.
            using var all=MeshUtility.AcquireReadOnlyMeshData(mesh);
            var data=all[0];
            Need(data.subMeshCount==1,"Unexpected batch subdivision.");
            using var vertices=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
            data.GetVertices(vertices);
            int count=data.GetSubMesh(0).indexCount;
            using var idx=new NativeArray<int>(count,Allocator.Temp);
            data.GetIndices(idx,0);
            var result=new List<Vector3>();
            for(int i=0;i<count;i+=3)
            {
                Vector3 a=owner.transform.TransformPoint(vertices[idx[i]]);
                Vector3 b=owner.transform.TransformPoint(vertices[idx[i+1]]);
                Vector3 c=owner.transform.TransformPoint(vertices[idx[i+2]]);
                if(Mathf.Abs(a.x-PanelX)>.00002f || Mathf.Abs(b.x-PanelX)>.00002f ||
                    Mathf.Abs(c.x-PanelX)>.00002f || Vector3.Cross(b-a,c-a).x<.000001f)
                    continue;
                result.Add(a);result.Add(b);result.Add(c);
            }
            return result;
        }
        static float Side(Vector3 a,Vector3 b,float y,float z)
            => (b.y-a.y)*(z-a.z)-(b.z-a.z)*(y-a.y);
        static bool SurfaceFace(List<Vector3> tris,float y,float z)
        {
            for(int i=0;i<tris.Count;i+=3)
            {
                var a=tris[i];var b=tris[i+1];var c=tris[i+2];
                if(Side(a,b,y,z)>=-1e-6f && Side(b,c,y,z)>=-1e-6f && Side(c,a,y,z)>=-1e-6f)
                    return true;
            }
            return false;
        }
        static void CinemaGeometry(MeshFilter accent,MeshFilter wall,MeshFilter frame,Mesh oldWall,Mesh oldFrame)
        {
            var red=SurfaceXTriangles(accent,accent.sharedMesh);
            var old=SurfaceXTriangles(wall,oldWall); old.AddRange(SurfaceXTriangles(frame,oldFrame));
            var patched=SurfaceXTriangles(wall,wall.sharedMesh); patched.AddRange(SurfaceXTriangles(frame,frame.sharedMesh));
            int before=0, after=0, redHits=0, blackBefore=0;
            for(int r=0;r<26;r++)
            for(int k=0;k<20;k++)
            {
                float y=.09f+(r+.51f)*4.30f/26;
                float z=19.82f+(k+.37f)*.36f/20;
                if(!SurfaceFace(red,y,z)) continue;
                redHits++;
                if(SurfaceFace(old,y,z)) { before++; if(y<.36f) blackBefore++; }
                if(SurfaceFace(patched,y,z)) after++;
            }
            Need(redHits==520 && before==520 && blackBefore>0 && after==0,
                "Actual Cinema depth surfaces failed: red/overlap before/after "+redHits+"/"+before+"/"+after);
            Debug.Log("SURFACE_GEOMETRY PASS: 520/520 formerly competing points now resolve to one visible jamb face.");
        }
        static bool CinemaSample(Vector3 origin,Vector3 ray)
        {
            if(ray.x>=-.05f)return false;
            Vector3 p=origin+ray*((PanelX-origin.x)/ray.x);
            return p.z>19.847f && p.z<20.153f && p.y>.47f && p.y<3.33f;
        }
        static bool SurfaceWine(Color32 a)=>a.r>=a.g+12 && a.r>=a.b+8 && a.r>=28;
        static bool SurfaceCream(Color32 a)=>a.g>=58 && a.g>=a.r*.76f && a.b>=a.g*.59f;
        static string ShopOldPacket(int rig,int finish)
        {
            if(rig==0 && finish==0) return
                "H4sIAAAAAAACA3WYT2hdVRDGH+0j+Iq8hHr3UkGzuBekCzle+uqzD7FZSXVRBBUkC1diEYL/oBANQWst4kLULIoWxT9oKYGgi5I8tMaI/6rgIguR"
                + "UEQKgiiI4Mp775nv3G/mnNvdj8zc75s5M/OgT/UuHp+Z9Kp/N6+uH1u+qedq/vmZ60eFy4dfHbSceQ7xWc+B957baPIRL1ziew1nnkN85vU4X8VT"
                + "PvSVX9KHf+WX/ENf+c2ieiP9VD75SfonP7ZfkX7v7pnJiXNPjy8vVX/PPV9eWgGXB94YtFx4DvFFz4HvObvR5CNeuMT3Gi48h/ii1Ue+iqd86Cu/"
                + "pA//yi/5h77yW0T1RvqpfPKT9E9+bL8i/fnDM5P5wy+Nb3/Ev3/N3337Cri89t6g5cxziK/eD/zjBf/+iBcu8b2GM88hPmv1ka/iKR/6yi/pw7/y"
                + "S/6hr/xmUb2Rfiqf/CT9kx/br0j/s/Mzk7OPz9/VP1n9/YjnN59YB5cP3DloeeQ5xI96Dpy/6PMRL1ziew2PPIf4UauPfBVP+dBXfkkf/pVf8g99"
                + "5XcU1Rvpp/LJT9I/+bH9ivS/2BhOHiyXxjfu2zy2vN/zwZVlcLl4Yq7lvucQ3+858JFfd5p8xAuX+F7Dfc8hvt/qI1/FUz70lV/Sh3/ll/xDX/nt"
                + "R/VG+ql88pP0T35svyL9xavDyfXbnh9fPL7ZvF/Nhy69AC5vvXeu5ZHnEF+9H3jtrZ0mH/HCJb7X8MhziB+1+shX8ZQPfeWX9OFf+SX/0Fd+R1G9"
                + "kX4qn/wk/ZMf269If2FvdvLH/cvjUwc3m9+Pmk+PPwGXTx6da7nwHOKr3w/w7vc7TT7ihUt8r+HCc4gvWn3kq3jKh77yS/rwr/ySf+grv0VUb6Sf"
                + "yic/Sf/kx/Yr0j90aXbyw78r44W97Sa/5m/eWQWX+973/N/oqya/5jpe2CnOPYf4Kn9wzvOnL/v8mut4Yac49xziq/z8Mc8fbPr8mut4Yac49xzi"
                + "8/reev7tqs+vuY4XdopzzyG+yn/2gNavmfUV555Zf+3aUNVfM9evOPfM9V/4eqj6XzP3X3Humfu/Mh2271l4Du9d5SvOPfP743uvr24rfWGnmPSF"
                + "Q/27blvVL+wUU/3Cof+/799W/Rd2iqn/wuH9P/rrS/X+wk4xvb9wmD/oY96gr5jmD/qYZ9SPeUf9imn+UT/2Cf3HvqH/imn/0H+1z4Vnfn/Uz/tP"
                + "bPc92l/0C/l2f+39MH4ifXMP7L4n95f17f7a+2HuUaRv7oHd92h/rb7dX3s/zD2K9M09sPse7a/V79pf5Jt7FOmbe2D3Pdrfrvoxv/Z+mHvUWT/v"
                + "P+1bcn9T74/9tffD3KPO9+f9Z327v13zD//2fph71Dn/vP/c/9T+sn7X7zfyzT0K+97rTVW+cMhff2iq7o+wU0z3Rzjonfpwqvon7BRT/4RD/x79"
                + "Zarur7BTTPdXOPT7/J9TNT/CTjHNj3CYH+hjHqGvmH5/oI95Q/2Yb9SvmPYH9WN/0H/sI/qvmH5/0X/sW/OedD+EnWK6H3h/fO++d7eUvrBTTPrC"
                + "of7XTm6p+oWdYqpfOPT/7Vu2VP+FnWLqv3B4/8W5LfX+wk4xvb9wmD/oY96gr5jmD/qYZ9SPeUf9imn+UT/2Cf3HvqH/imn/0H+1z3Q/8P6on/ef"
                + "2O57tL/oF/Lt/tr7YfxE+uYe2H1P7i/r2/2198Pco0jf3AO779H+Wn27v/Z+mHsU6Zt7YPc92l+r37W/yDf3KNI398Due7S/XfVjfu39MPeos37e"
                + "f9q35P6m3h/7a++HuUed78/7z/p2f7vmH/7t/TD3qHP+ef+5/6n9Zf2u32/km3vkxv8MJ3//VMd/3vz/cc3uzBlwubY723LmOcRn1XsJj+/w+YgX"
                + "LvG9hjPPIT5r9ZGv4ikf+sov6cO/8kv+oa/8ZlG9kX4qn/wk/ZMf26+kfs03fHxF6QsHvYYpXzjUv7B3RdUvHPrXMPVP2CkmfZsPfeWX9OFf+SX/"
                + "0Fd+s6jeSD+VT36S/smP7Vek/z/v5nqUgh0AAA==";
            if(rig==0 && finish==2) return
                "H4sIAAAAAAACA3WbbYjmVRnGp5wWN3RWQrOYoaJnRAXFpKeOT7BNOw5rvhAoKoWDCIaUKbQFLSrSulbuYipqJdqr9CHTWkzaxUDnRXfHpTSzgljK"
                + "QsREUAgl/WLSc/7nvu7nuu5z/h9/7Ln/13W/nZk54mnveuFTRy0uXnHCZ47+1S+27TpqKmV+9cJTwKMdNxJPF/bz01MJfOSPD3fxOG88wvc6ni7s"
                + "56eLHsfLeYqHvvglffgXv+Qf+uJ3usq30m/Fk5+mf/IT61Xp33DxpsW0d33rH+5/ZNuu2cKnLt+yYDy6Y/fmCc8V9vNzUwn8icv3d/E4bzzC9zqe"
                + "K+zn5yb6iJfzFA998Uv68C9+yT/0xe9clW+l34onP03/5CfWq9K/89pNi7de8/LWE78w/vdB4Ste2rVgPDpzD/F8YT8/P5XAM78u8ThvPML3Op4v"
                + "7OfnJ/qIl/MUD33xS/rwL37JP/TF73yVb6Xfiic/Tf/kJ9ar0j/yuc3iPzP7v+7LmyX/zJw/GPo4D//4HvxDL+ojXs5TPPTFL+nDv/gl/9AXv/NV"
                + "vpV+K57r3/LP9Q/1qvTfPGXT4t0f+NbCqxeO+eOFn3n6u+DR8fs2T3hY2M8PpxL4+H37u3icNx7hex0PC/v54UQf8XKe4qEvfkkf/sUv+Ye++B1W"
                + "+Vb6rXjy0/RPfmK9Kv1nnt60eEE699M7to7//ezCL1x/MXi09b2bJ7xU2M8vTSXw9KUlHueNR/hex0uF/fzSRB/xcp7ioS9+SR/+xS/5h774Xary"
                + "rfRb8eSn6Z/8xHo19c94/ouif+gjX5V4Z4v385Z/Zq5/Ps/1c7b6+XnSZ/+teK5/S5/r3/LP9Yv6dL7Sb8WTn6Z/8hPr1dTfu22X6F/84rcl3tni"
                + "/bzln5nrn89z/Zytfn6e9Nl/K57r39Ln+rf8c/2iPp2v9Fvx5Kfpn/zEejX1bzj+dtHffuBuiXe2eD9v+Wfm+ufzXD9nq5+fJ33234rn+rf0uf4t"
                + "/1y/qE/nK/1WPPlp+ic/sV5N/Wtf/qHop733S7yzxft5yz8z1z+f5/o5W/38POmz/1Y817+lz/Vv+ef6RX06X+m34slP0z/5ifWq9F//88zizpVv"
                + "Ltzy/pXu53fmmdN3g0dPnX/chIeF/fz45zd4/feHu3icNx7hex0PC/v54UQf8XKe4qEvfkkf/sUv+Ye++B1W+Vb6rXjy0/RPfmK9Kv0vPbdl8Qdn"
                + "P7QwNbXS9S/ziUf2gUfp3OMmvFTYz4/7B/7sC4e7eJw3HuF7HS8V9vNLE33Ey3mKh774JX34F7/kH/rid6nKt9JvxZOfpn/yE+tV6e9c2bL40p92"
                + "j3mj+/sh87Nv3Qwebftt4TfOear7+yFzPm+chAeF/fw4/vR7Cv/vJyU+cz5vnIQHhf38OP6BrxQ+6UiJz5zPGyfhQWE/P46/6KzCd75W4jPn88ZJ"
                + "eFDYz4/j355W/cysLzwozPo7j8xI/pk5f+FBYc7/ysdmpP6Zuf7Cg8JS/0dmJv2cL+z9zvVnHhTm/uN7P7p+Q/SNkzDpG3v+dw02JH/jJEz5G3v9"
                + "r37lkNTfOAlT/Y29/+/89ZD03zgJU/+Nff6gj3mDvjDNH/Qxz8gf8478hWn+kT/2CfXHvqH+wrR/Xn/e5/nC3H/kz/tPHPe92l/Uy+cn7G+8P4Kf"
                + "Sj/cB3Hfm/vL+nF/4/0R7qNKP9wHcd+r/Y36cX/j/RHuo7r+eh/Efa/2t6p/z/56/fU+quuv90Hc92p/+/LH/Mb7I9xHvfnz/tO+Nfe31X/sb7w/"
                + "wn3U23/ef9aP+9s3//Af749wH/XOP++/1L+xv1L/np/fXn+9j9IN39uyeNVV3ynnZwu/euEe8GjnbYWfO/mp7v08cz5vnIRnC/v5cfyN1xX+8ZUl"
                + "PnM+b5yEZwv7+XH8PZcVvuvWEp85nzdOwrOF/fxsqXfm++4t8ZnzeeMkPFvYz4/jjz1B9TOzvvBsYdY/+a0ZyT8z5y88W5jzP/3FGal/Zq6/8Gxh"
                + "rv+p/5iZ9HOusPd7HC88W5j7j++t3Lch+sZJmPSNPf/XL9+Q/I2TMOVv7PV/55MbUn/jJEz1N/b+v3nKhvTfOAlT/419/qCPeYO+MM0f9DHPyB/z"
                + "jvyFaf6RP/YJ9ce+of7CtH+ov+zzXGHuP/Ln/SeO+17tL+qF+Li/8f4Ifir9cB/EfW/uL+vH/Y33R7iPKv1wH8R9r/Y36sf9jfdHuI8q/XAfxH2v"
                + "9jfq9+0v4sN9VOmH+yDue7W/ffljfuP9Ee6j3vx5/2nfmvvb6j/2N94f4T7q7T/vP+vH/e2bf/iP90e4j3rnn/ef69/aX9bv+/mN+HAfpWPeXX6f"
                + "+NvPy98vmW/6/s3g0dffmen4rP3l95fM+bxxEh4U9vPj+Cf/W/jqx0p85u73qcJJeFDYz4/j3/ea6mdmfeFBYda/7pWZST7zhT3f/N9vmQeFOX98"
                + "7xt3qb5xEiZ9Y89/6VbN3zgJU/7GXn/oo97QF6b6Q1/6OV+Y84c+95849rvZP6pX1b84P8FPpR/mIfa76l/U7+sf+6d5rPTDPMR+N/vXyh/9i/MT"
                + "5rE3f+4/67f6x/p9+8v+aR69349+6LDEG3v8Bz92WObPOAnT/Bm73gXpsNTPOAlT/Yy9ftBHP6AvTPsHfdS7y4fmxzgJ0/wgf3zv88eqvnESJn1j"
                + "z/+kTZq/cRKm/I29/tBHvaEvTPWHvvST5gf5Q5/7Txz73ewf1avqX5yf4KfSD/MQ+131L+r39Y/90zxW+mEeYr+b/Wvlj/7F+Qnz2Js/95/1W/1j"
                + "/b79Zf80j/7eNzW1Ju8Hxv5+8NBVa/L+aJyE6f3R2N8b9j++Ju8nxkmY3k+M/f3kn2+tyfurcRKm91djf28575h1eT8yTsL0fmTs70fQx3sU9IXp"
                + "/Rn6eG9C/njfQv7C9H6G/PF+hvrjPQ71F6b3d6+/vbd1/aT3Q+MkTO+H6D++d8m9q6JvnIRJ39jzP39xVfI3TsKUv7HX/6NHr0r9jZMw1d/Y+3/g"
                + "jRXpv3ESpv4b+/xBH/MGfWGaP+hjnpE/5h35C9P8I3/sE+qPfUP9hWn/vP68z/R+iP4jf95/4rjv1f6iXj4/YX/j/RH8VPrhPoj73txf1o/7G++P"
                + "cB9V+uE+iPte7W/Uj/sb749wH9X11/sg7nu1v1X9e/bX66/3UV1/vQ/ivlf725c/5jfeH+E+6s2f95/2rbm/rf5jf+P9Ee6j3v7z/rN+3N+++Yf/"
                + "eH+E+6h3/nn/pf6N/ZX69/z89vrrfeTvfd15ej8w9veDvdvX5P3ROAnT+6OxvzdcsntN3k+MkzC9nxj7+8l5D67J+6txEqb3V2N/b7no0TV5PzJO"
                + "wvR+ZOzvR9DHexT0hen9Gfp4b0L+eN9C/sL0fob88X6G+uM9DvUXpvd31B/vbV0/6f3QOAnT+yH6j+/t/N2q6BsnYdI39vwfunFV8jdOwpS/sdf/"
                + "wCWrUn/jJEz1N/b+7ztnVfpvnISp/8Y+f9DHvEFfmOYP+phn5I95R/7CNP/IH/uE+mPfUH9h2j/UX/aZ3g/Rf+TP+08c973aX9QL8XF/4/0R/FT6"
                + "4T6I+97cX9aP+xvvj3AfVfrhPoj7Xu1v1I/7G++PcB9V+uE+iPte7W/U79tfxIf7qNIP90Hc92p/+/LH/Mb7I9xHvfnz/tO+Nfe31X/sb7w/wn3U"
                + "23/ef9aP+9s3//Af749wH/XOP+8/17+1v6zf9/Mb8eE+8veeO55YkfcDY38/+M9fVuT9yTgJ0/uTsb83DP6+Iu8nxkmY3k+M/f0E+niPgb4wvb9B"
                + "H+8tXT70fmSchOn9CPnje2f8RvWNkzDpG3v+b/9S8zdOwpS/sdcf+qg39IWp/tCXftL7EfKHPvefOPa72T+qV9W/OD/BT6Uf5iH2u+pf1O/rH/un"
                + "eaz0wzzEfjf718of/YvzE+axN3/uP+u3+sf6ffvL/mkevd87tq5LvLHHP/e5dZk/4yRM82fsetOXrkv9jJMw1c/Y6wd99AP6wrR/0Ee9u3xofoyT"
                + "MM0P8sf3jjtN9Y2TMOkbe/7Pz2v+xkmY8jf2+kMf9Ya+MNUf+tJPmh/kD33uP3Hsd7N/VK+qf3F+gp9KP8xD7HfVv6jf1z/2T/NY6Yd5iP1u9q+V"
                + "P/oX5yfMY2/+3H/Wb/WP9fv2l/3TPKbtb+bfh3YtHHhjvfv/NzJf8dIe8OiVf2+Z8LCwnx9OJfDebU908ThvPML3Oh4W9vPDiT7i5TzFQ1/8kj78"
                + "i1/yD33xO6zyrfRb8eSn6Z/8xHo19TOv/PSg6Bu7XscUb+z53/naQcnf2OvXMdXPOAmTfoyHvvglffgXv+Qf+uJ3WOVb6bfiyU/TP/mJ9ar0Hzxz"
                + "y2Lae9PCoZ+N+3FZ4Ye/tgc8Ovoa4uXCfn55KoH/9WyJx3njEb7X8XJhP7880Ue8nKd46Itf0od/8Uv+oS9+l6t8K/1WPPlp+ic/sV5N/cy3nfik"
                + "6Bu7XscUb+z5P7D9Scnf2OvXMdXPOAmTfoyHvvglffgXv+Qf+uJ3ucq30m/Fk5+mf/IT69XUz3zp7apv7HodU7yx57/jcc3f2OvXMdXPOAmTfoyH"
                + "vvglffgXv+Qf+uJ3ucq30m/Fk5+mf/IT69XUz/zh9xwUfWPX65jijT3/0fCg5G/s9euY6mechEk/xkNf/JI+/Itf8g998btc5Vvpt+LJT9M/+Yn1"
                + "qvT/D3ODX/kCSwAA";
            if(rig==1 && finish==0) return
                "H4sIAAAAAAACA22cf8yeZ1XHmzlxkrlCVwayKkVZUNdlLpHcedzW53FRNyM/VATBqFkILghkCz/cqiu02qeZS186oS9hW1/GYO9qR18HrA9Ft9dt"
                + "hYHACgZ8XSKELMuMGBcUWDAIZrHn3Oec6/u9zvnzm/ec9/u5ft73c67c1x1nfOZ75528bsuPXHr5s39v597zNw2i/2XXj89MT/5r93Ob3jbqiN+2"
                + "aXC9/6nvTCXf401P/P+p3jbqiN82+mE+xUO++xMv+Ds/8QK/+xPvttTe5F/lA0/JDzx9fyX/s894vuj79e+Xjvr2216/0/Tk99+4uenLRh3xl20a"
                + "XOv/u3TUEm964v9P9WWjjvjLmr/nUzzkuz/xgr/zEy/wuz/xXpbam/yrfOAp+YGn76/kv2Xfc09edN9P7fznV7xh594bR/2F63dOTU+OHN7c9O5R"
                + "R/zuTUPTV0wlv8WrnrT/d1rvHnXE70b/MZ/iKX/0J17yH/mJl/hHf+Ldndqb/Kt84Cn5gafvr9Jf9B3/fSW133T4qYZ809H+ZzaOUv+bjv5TDf1n"
                + "eiAN/n2++xMv+Ds/8QK/+xPv7tTe5F/lA0/JDzx9f5X+op+8+xj5mw4/1ZBvOtq/Zd+3qf2mo/9UQ/+ZHkiDf5/v/sQL/s5PvMDv/sS7O7U3+Vf5"
                + "wFPyA0/fX8n/vd867+Q5F10xlf1pz75R/8/Pvdz15Dmv29z0fNQRP980uJb9TPI93vTE/5/q+agjft78PZ/iId/9iRf8nZ94gd/9iXee2pv8q3zg"
                + "KfmBp++v5P/SS7acvP83Xj797Pa/3rnnwKivuHq/68n+pzY3vTTqiF/aNLi+ceuXNd/jTU/8/6leGnXELzV/z6d4yHd/4gV/5yde4Hd/4l1K7U3+"
                + "VT7wlPzA0/dX8j/x9OaTO656x/TWa9+3c8+hUe/as9v15JZPg14edcQvbxpcH/3co5rv8aYn/v9UL4864pebv+dTPOS7P/GCv/MTL/C7P/Eup/Ym"
                + "/yofeEp+4On7K/mLftf0NdPnvO42ff8V/bNff73rieuLv/GIvr96vOkY75de8h+6fkW/5wPXutbxDj1v42865u91W87V9evxpif+/1TP2/w3PZAG"
                + "/z7f/YkX/J2feIHf/Yl3ntqb/Kt84Cn5gafvr+Qv433xb//h9Afv/s+dew6P+sa/usa1jlfolVFH/Mo43qL3P/XcqeR7vOmJ/z/VK6OO+JXm7/kU"
                + "D/nuT7zg7/zEC/zuT7wrqb3Jv8oHnpIfePr+Sv6+Ht7xpu/Q+jEd6+cL158zxfVjGvbL7dM9d+F+rBr229N6FfdT1TF/73zhVPM93nQ8P1Svtvlv"
                + "eiAN/n2++xPvKj5/tpN/z+/+xLua2pv8q3zgKfmBp++v5O/75b1Xvni651jbf03Hfqt6re2fpmP/P/H05Zrv8abj+aF6rT0/TA+kwb/Pd3/iBX/n"
                + "J17gd3/iXUvtTf5VPvCU/MDT91fy9/Xw5vWXTHH9mI7184N3/zKtH9Mx3vJO6PvnZ7fvda3jHRr2T9Mxf7/yM2+J54/Em574/1MNzw/TA2nw7/Pd"
                + "n3jB3/mJF/jdn3jnqb3Jv8oHnpIfePr+Sv4y3q95wVumj7/qFbF/3vmqd7rW8Qpt+2fE2/4p+ps//JN4/ki86Yn/P9X2/Ij4lebv+RQP+e5PvODv"
                + "/MQL/O5PvCupvcm/ygeekh94+v5K/r4eVh75LVo/pmP9XHjTNbR+TMd4r2173xTf/03Hfqsa3t9Nx/y9/bYPT/H3h+l4fqiG3y+mB9Lg3+e7P/GC"
                + "v/MTL/C7P/EupfYm/yofeEp+4On7K/n7fvnij5/+O7z/m479VjW8v5uO/f+CZ314ir8/TMfzQzX8fjE9kAb/Pt/9iRf8nZ94gd/9iXc5tTf5V/nA"
                + "U/IDT99fyd/Xw543L9P6MR3r5x9/80O0fkzD+8bRGH/ZX03Hfqua6gdHaf7e98FPxfyVeNPx/FAN89/0QBr8+3z3J16qHxwl/57f/Yl3KbU3+Vf5"
                + "wFPyA0/fX8nf98vJ4miMv+yvpmO/Vb3c9k/Tsf9f/uxPxfyVeNPx/FC93J4fpgfS4N/nuz/xgr/zEy/wuz/xLqf2Jv8qH3hKfuDp+yv5+3q49dqP"
                + "0voxHevn8Vd9ktaP6Rjvb7zkQXr/Nx37rWp4fzcd8/fRD3+Jfn+YjueHavj9YnogDf59vvsTL/g7P/ECv/sT72pqb/Kv8oGn5Aeevr+Sv++Xv/N3"
                + "D9L7v+nYb1XD+7vp2P9fe86X6PeH6Xh+qIbfL6YH0uDf57s/8YK/8xMv8Ls/8a6l9ib/Kh94Sn7g6fsr+ft6+PjbH6b1YzrWz/df/SitH9Pwvr4R"
                + "7+8PfujPXet4h6bfPxv0++PJu5+M3x8Sb3ri/081/H4xPZAG/z7f/YmXfv9skH/P7/7EO0/tTf5VPvCU/MDT91fyl/FeP37N6d+rGzH+P/bUda51"
                + "vELb+Ee8jb/o67Y8GfNX4k1P/P+ptvkf8WvN3/MpHvLdn3jB3/mJF/jdn3jXUnuTf5UPPCU/8PT9lfxbPe0xWj+mJ62e/QStH9N6XjTcfDOdP114"
                + "00E6Pwpt50cRb+dfovH8TeLx/Cy0nZ9F/Lz54/lVlY/nb5U/nr9V/Hh+1vtDfPKv8oGn5Aeevr+S/1gvP0j18z89dJTq36Gjfn6Q6vei8fxA4rH+"
                + "H3ru5wEHu/r9Qaq/V/l4flD54/lBxc/1f/aH+ORf5QNPyQ88fX8lf1lvX3vmg2N9+/io997+Ede6XkIvRh3xi3G9idZ6+PFRS7zpif8/1YtRR/yi"
                + "+Xs+xUO++xMv+Ds/8QK/+xPvIrU3+Vf5wFPyA0/fX8lf9HVbDtH5wRVXv5/OD0Tj+YHE4/mBjCfWz7/71b+l+nfo1Tb+WL8XjecHEo/1/9Crbf5j"
                + "/R7zKR7y8fyg8sfzg4of6/+9P8Qn/yofeEp+4On7K/nLeH/uvI9Q/fyt9x2h+ndoe35FvD2/ROP5gcRj/T+0Pb8jfq35Y/29ysfzg8ofzw8qfqz/"
                + "9/4Qn/yrfOAp+YGn76/k7+sBzw9kveD5gWg8P5B4PD+Q8dT69oG2/5qO/Vb1Uht/0zF/tR5+oO3/puP5oXqpzX/TA2nw7/Pdn3jB3/mJF/jdn3iX"
                + "UnuTf5UPPCU/8PT9lfx9v9T6Nuy/pmO/VQ37p+nY/7UeDvu/6Xh+qIbnh+mBNPj3+e5PvODv/MQL/O5PvIvU3uRf5QNPyQ88fX8lf18PeH4g6wXP"
                + "D0Tj+YHE4/nB+H6xa7rnAXyfUQ3vK6f1Or6PqI75+xfvP6D5Hm865r/q9Tb/TQ+kwb/Pd3/iXcf3t13k3/O7P/Gup/Ym/yofeEp+4On7K/n7eD/n"
                + "dX8W50cyP0zHfFG90sbfdMzfs884EOdfEm865r/qlTb/TQ+kwb/Pd3/iBX/nJ17gd3/iXUntTf5VPvCU/MDT91fy9/XwpVO7af2YjvVz75U30/ox"
                + "HeOt50P2/n7Dgx9yreMdGt7fTcf81fMk+/0h8aYn/v9Uw+8X0wNp8O/z3Z94wd/5iRf43Z9456m9yb/KB56SH3j6/kr+Mt5Xnf+B8XzI9s9vnTjs"
                + "WscrtO2fEW/7p2g9T7L9X+JNT/z/qbbnR8Qvmr/nUzzkuz/xgr/zEy/wuz/xLlJ7k3+VDzwlP/D0/ZX8fT3g+ZusFzx/E43nbxKP52/j+/lR+v1u"
                + "OvZb1XN8nz9K81fPk+D3u+l4fqiG+W96IA3+fb77E+8cf/8cJf+e3/2Jd57am/yrfOAp+YGn76/k7/slnj/J/ornR6GX2/6J51+i8fxN4vH8LPRy"
                + "e37g+RfmUzzk4/lb5Y/nbxU/np/1/hCf/Kt84Cn5gafvr+Tv6wHP32S94PmbaDx/k3g8f5Px1PMhG/9bPn23ax3v0DD+pmP+6nmSzV+JNz3x/6ca"
                + "5r/pgTT49/nuT7zg7/zEC/zuT7zz1N7kX+UDT8kPPH1/JX8Z74OnDo/nQzb+v/SmO13reIW28Y94G3/Rep5k81fiTU/8/6m2+R/xy83f8yke8t2f"
                + "eMHf+YkX+N2feJdTe5N/lQ88JT/w9P2V/H094PmbrBc8fxON528Sj+dv4+/bjagfyfuJ6XhfUb2Kv4c3qP6l50l3tfcn0/H+pRrqZ6YH0uDf57s/"
                + "8a5i/WCD/Ht+9yfe1dTe5F/lA0/JDzx9fyV/f9/A8yd5P8Hzo9Br7f0Dz79E4/mbxOP5Wei19v6F51+YT/GQj+dvlT+ev1X8eH7W+0N88q/ygafk"
                + "B56+v5J/q0c/RusHz99E4/mbxOP52zd/+Ak6f/r6/56g86PQdn4U8Xb+JRrP3yQez89C2/lZxM+bP55fVfl4/lb54/lbxY/nZ70/xCf/Kh94Sn7g"
                + "6fsr+ct6k3cJ/P7rI7/2GH2/FdrqdxFv9UfR+P2bxOP3a6GtfhnxS80fvx+r8vH7t8ofv3+r+PH7td4f4pN/lQ88JT/w9P2V/GW9XX/zF+n7r20X"
                + "/BN9vxXanl8Rb88v0fj9m8Tj92uh7fkd8cvNH78fq/Lx+7fKH79/q/jx+7XeH+KTf5UPPCU/8PT9lfxFv2j/A/T923e/+g/0/Zto/P5N4vH7NxlP"
                + "PV+18Z++7MuudbxDw/ibjvmr57E2fyXe9MT/n2qY/6YH0uDf57s/8YK/8xMv8Ls/8S6l9ib/Kh94Sn7g6fsr+ct475w+Mp6v2vPr3772edc6XqHt"
                + "+RXx9vwSreex9vyVeNMT/3+q7fkd8WvN3/MpHvLdn3jB3/mJF/jdn3jXUnuTf5UPPCU/8PT9lfx9PeD5tawXPL8WjefXEo/n1+P+uD1+P4376/b4"
                + "/RR6jvvp9vj9J1rPY/e1/d90PD9Uz9v8Nz2QBv8+3/2Jd47Pn+3k3/O7P/HOU3uTf5UPPCU/8PT9lfx9v9Tz1cNt/zUd+63qlbZ/mo79X89jD7f9"
                + "33Q8P1SvtOeH6YE0+Pf57k+84O/8xAv87k+8K6m9yb/KB56SH3j6/kr+vh7w/FrWC55fi8bza4nH82sZTz1ftd9PFzzrK651vEOvtvE3HfNXz2Pt"
                + "95/Em574/1O92ua/6YE0+Pf57k+84O/8xAv87k+8q6m9yb/KB56SH3j6/kr+Mt4H3vY5+v7rF3/iUfp+K7SNf8Tb+IvG798kHr9fC23zP+JXmj9+"
                + "P1bl4/dvlT9+/1bx4/drvT/EJ/8qH3hKfuDp+yv5+3rA82tZL3h+LRrPryUez6/H94tdU3z/Nx37rWp6f9s1xfcnPY+F3x+m4/mhGt6/TA+kwb/P"
                + "d3/ipfe3XeTf87s/8S6l9ib/Kh94Sn7g6fsr+ft+qeerx9r+azr2W9Vrbf80Hfu/nscea/u/6Xh+qF5rzw/TA2nw7/Pdn3jB3/mJF/jdn3jXUnuT"
                + "f5UPPCU/8PT9lfx9PeD5tawXPL8WjefXEo/n1+P7xdHYP+X93nS876texfeRo7T/63nSXe33h+n4/aIanh+mB9Lg3+e7P/Gu4vvbUfLv+d2feFdT"
                + "e5N/lQ88JT/w9P2V/P19Xc+H4P3fdLzvq4b3d9Px+0PPk+D3h+n4/aIafr+YHkiDf5/v/sQL/s5PvMDv/sS7ltqb/Kt84Cn5gafvr+Tv6wHP32S9"
                + "4PmbaDx/k3g8f5P/pedDtn++9JLPu9bxDg37p+mYv3qeZPu/xJue+P9TDc8P0wNp8O/z3Z94wd/5iRf43Z94l1J7k3+VDzwlP/D0/ZX8Zby//56H"
                + "xvMhe/+44+cfca3jFdrePyLe3j9E63mSvT9JvOmJ/z/V9v4V8SvN3/MpHvLdn3jB3/mJF/jdn3hXUnuTf5UPPCU/8PT9lfx9PeD5m6wXPH8Tjedv"
                + "Eo/nb+P7+UaM//h+vxHjH3oJ3+c3aP7qedKB9vvDdPx+UQ3z3/RAGvz7fPcn3iX8/bNB/j2/+xPvUmpv8q/ygafkB56+v5K/v6/r+dDx9v5vOt73"
                + "VS/a+7vp+P2h50nH2+8P0/H7RfWi/X4xPZAG/z7f/YkX/J2feIHf/Yl3kdqb/Kt84Cn5gafvr+Tf6mmP0frB87exnv0ErR88f7v12q/R+dOBtz5O"
                + "50eh7fwo4u38SzSev0k8np+FtvOziJ83fzy/qvLx/K3yx/O3ih/Pz3p/iE/+VT7wlPzA0/dX8l98/nknZSyvuPqPd+69cNTPbJw1Mz255prNTe8Y"
                + "dcTv2DS4/uz2b08l3+NNT/z/qd4x6ojf0fw9n+Ih3/2JF/ydn3iB3/2Jd0dqb/Kv8oGn5Aeevr+Sv9/XfePWO2Z4/7fpuO9bNdzfbTruH7/3ypMz"
                + "vH/cdNxfrhruLzc9kAb/Pt/9iRf8nZ94gd/9iXdbam/yr/KBp+QHnr6/kr/f161/h/u/Tcd936rh/m7Tcf+4/j+4f9x03F+uGu4vNz2QBv8+3/2J"
                + "F/ydn3iB3/2J97LU3uRf5QNPyQ88fX8lf7+v+NZrT/8d7j82Hfcdq4b7i03H/csvvP6eGd6/bDrub1YN9zebHkiDf5/v/sQL/s5PvMDv/sS7O7U3"
                + "+Vf5wFPyA0/fX6W/6Ff/wkfJ33T4qYZ809H+xy75JLXfdPSfaug/0wNp8O/z3Z94wd/5iRf43Z94d6f2Jv8qH3hKfuDp+6v0F73537n9psNPNeSb"
                + "jva/91sPU/tNR/+phv4zPZAG/z7f/YkX/J2feIHf/Yl3d2pv8q/ygafkB56+v5K/39ct+xPe/2067vtWDfd3m477x2U/w/vHTcf95arh/nLTA2nw"
                + "7/Pdn3jB3/mJF/jdn3jnqb3Jv8oHnpIfePr+Sv5+38nL/ujOmdcf5X4U03Ffimq4P8h03N/ytstXZ14/lXjTcf+Larg/yfRAGvz7fPcnXvB3fuIF"
                + "fvcn3tXU3uRf5QNPyQ88fX8lf7/vZMu+038/3O5PMR33paheafefmI77Ww69YHXm9R+JNx33v6heafe/mB5Ig3+f7/7EC/7OT7zA7/7Eu5Lam/yr"
                + "fOAp+YGn76/k7/fBfPQ7d87w/hjTcX/M/91z1wzvjzEd433F1cdmeP+36bjvWzXcH2Q65u+7ph+b4f3jpuP+ctVwf5LpgTT49/nuT7zg7/zEC/zu"
                + "T7zz1N7kX+UDT8kPPH1/JX+/r/tF+4/N8P5v03Hft2q4v9t03D9+5ws/NsP7x03H/eWq4f5y0wNp8O/z3Z94wd/5iRf43Z94V1J7k3+VDzwlP/D0"
                + "/ZX8fT2cePoYrR/TsX7OWruX1o/pGO+rnvj4DO+PNB33RaqG+x9Nx/zd9/BihvdXmo77L1XD/ZemB9Lg3+e7P/GCv/MTL/C7P/EupfYm/yofeEp+"
                + "4On7K/n7fY8XPOsTM68/yv2QpuO+SNWLdv+j6bi/8sjhxczrpxJvOu6/VL1o91+aHkiDf5/v/sQL/s5PvMDv/sS7SO1N/lU+8JT8wNP3V/L39bD+"
                + "zk/Q+jEd6+ecixa0fkzHeL/yDSdm7f6Aa13Hfqt6vY2/6Zi/N//K/TO//0DiTcfzQ/V6m/+mB9Lg3+e7P/GCv/MTL/C7P/Gup/Ym/yofeEp+4On7"
                + "K/n7fnnhTSdo/zUd+61q2D9Nx/6/tu1+2v9Nx/NDNTw/TA+kwb/Pd3/iBX/nJ17gd3/iXUntTf5VPvCU/MDT91fy9/Xwme+doPVjOtbP1nv/ntaP"
                + "6Rjv333yAZo/pmO+qIbxNx3z95ZPP0Tz13TMf9Uw/00PpMG/z3d/4gV/5yde4Hd/4l1P7U3+VT7wlPzA0/dX8vfxvuSsdZo/pmO+qIbxNx3z974P"
                + "PkTz13TMf9Uw/00PpMG/z3d/4gV/5yde4Hd/4l1J7U3+VT7wlPzA0/dX8m/3Z67P+P7MdVo/51/8EK0f03HfI9Yv5H5IrD+EhvsfsX4iGus3Eo/1"
                + "l9Bw/yXWTzCf4iEf6zeVP9ZvKn6sv/T+EJ/8q3zgKfmBp++v5O/fy2p9Ae5/MB33PaiG789Nx/e/Wo+A+ydMx/0VquH7e9MDafDv892feMHf+YkX"
                + "+N2feOepvcm/ygeekh94+v5K/n5fA9Yv5H4HrD+EhvuDsH4iGus3Eo/1l9BwfxLWTzCf4iEf6zeVP9ZvKn6sv/T+EJ/8q3zgKfmBp++v5O/fE2P9"
                + "Rr43xvqNaKzfSDzWb2Q8L3387hh/uR/SdNwXqRrG33TM3xsevCfmr8SbjvsvVcP8Nz2QBv8+3/2JF/ydn3iB3/2Jd57am/yrfOAp+YGn76/k7/c9"
                + "/uSZR+L3k9wPaTrui1S9aPc/mo77K2+/7Z74/SfxpuP+S9WLdv+l6YE0+Pf57k+84O/8xAv87k+8i9Te5F/lA0/JDzx9fyX/dv/FkRnff3GE1s8Z"
                + "F95D68d0jDfW/+R+FKzfhYbxx/qjaKx/SjzWL0PD/Of640GqH1b5WP+s/LH+WfFz/ZL9IT75V/nAU/IDT99fyd/vO9H63PF2f4rpuC9F9aLdf2I6"
                + "7m/Ret7xdn+L6bj/RfWi3f9ieiAN/n2++xMv+Ds/8QK/+xPvIrU3+Vf5wFPyA0/fX8nf1wPWP2W9YP1TNNY/JR7rnzKeWp+D/dd07LeqYfxNx/zV"
                + "eh7s/6bj+aEa5r/pgTT49/nuT7zg7/zEC/zuT7zz1N7kX+UDT8kPPH1/JX/fL7U+d6jtv6Zjv1W93PZP07H/az3vUNv/TcfzQ/Vye36YHkiDf5/v"
                + "/sQL/s5PvMDv/sS7nNqb/Kt84Cn5gafvr+Tv6wHrn7JesP4pGuufEo/1TxlPrc/B/DEd80U1jL/pmL9az4P5azrmv2qY/6YH0uDf57s/8YK/8xMv"
                + "8Ls/8c5Te5N/lQ88JT/w9P2V/H28tT4H7y+mY76ohvcP0zF/tZ4H70+mY/6rhvcv0wNp8O/z3Z94wd/5iRf43Z94F6m9yb/KB56SH3j6/kr+vh6w"
                + "/inrBeuforH+KfFY/5Tx1PrcXe39xXS8r6iG+7dMx/zVet5d7f3JdLx/qYb7x0wPpMG/z3d/4gV/5yde4Hd/4l1N7U3+VT7wlPzA0/dX8vf3Da3P"
                + "wf13puN9RTXcX2c63p+0ngf375mO9y/VcH+f6YE0+Pf57k+84O/8xAv87k+8y6m9yb/KB56SH3j6/kr+7f6y9RnfX7ZO6wfrnxKP9U+5Twvrf3I/"
                + "F9bvQsP9W1h/FI31T4nH+mVouH8M64+YT/GQj/XPyh/rnxU/1i97f4hP/lU+8JT8wNP3V/L375W0PgffD5qO7wVVw/dLpuP7K63nwfeLpuP7R9Xw"
                + "/ZbpgTT49/nuT7zg7/zEC/zuT7xLqb3Jv8oHnpIfePr+Sv7+vZ/W54637wdNx/eCqhft+z/T8f2i1vOOt+8XTcf3j6oX7ftH0wNp8O/z3Z94wd/5"
                + "iRf43Z94F6m9yb/KB56SH3j6/kr+/j0X1j/ley+sf4rG+qfEY/1TxlPrc/D9oOn4XlA1jL/pmL9az4PvF03H94+qYf6bHkiDf5/v/sQL/s5PvMDv"
                + "/sS7lNqb/Kt84Cn5gafvr+Tv3/th/U++D8T6XWj4/g/rj6Kx/inxWL8MDd8/Yv0R8yke8rH+Wflj/bPix/pl7w/xyb/KB56SH3j6/kr+7fvjIzP+"
                + "/vgIrR+sf0o81j9lPLW+8EDbf03Hfqt6vY2/6Zi/Wo94oO3/puP5oXq9zX/TA2nw7/Pdn3jB3/mJF/jdn3jXU3uTf5UPPCU/8PT9lfx9v9T6Any/"
                + "bjr2W9Xw/bnp2P+1HgHfz5uO54dq+P7e9EAa/Pt89yde8Hd+4gV+9yfeldTe5F/lA0/JDzx9fyV/Xw9Yv5H1gvUb0Vi/kXis38h4Yv1C7hfC+kNo"
                + "uL8O6yeisX4j8Vh/CQ3392H9BPMpHvKxflP5Y/2m4sf6S+8P8cm/ygeekh94+v5K/n5fkNYX4P4h03HfkGq4P8h03H+k9Qi4/8h03J+kGu5PMj2Q"
                + "Bv8+3/2JF/ydn3iB3/2Jdy21N/lX+cBT8gNP31/J39cD1m9kvWD9RjTWbyQe6zcynlpfgPljOuaLahh/0zF/tR4B89d0zH/VMP9ND6TBv893f+IF"
                + "f+cnXuB3f+Kdp/Ym/yofeEp+4On7K/n7eGt94XibP6ZjvqhetPE3HfNX6xHH2/w1HfNf9aLNf9MDafDv892feMHf+YkX+N2feBepvcm/ygeekh94"
                + "+v5K/u3+i/UZ33+xTusH6zcSj/UbuY8B6xdyvwPWH0LD/Q1YPxGN9RuJx/pLaLi/AusnmE/xkI/1m8of6zcVP9Zfen+IT/5VPvCU/MDT91fy9/sa"
                + "Lrzpjhne/2A67ntQDfc3mI77J57ZeHiG90+YjvsrVMP9FaYH0uDf57s/8YK/8xMv8Ls/8e5I7U3+VT7wlPzA0/dX8n/R/uedPHL4Vy898fSPzvY8"
                + "Oupv/805M9OTN14K+tSoI/7UpsH1K99wluZ7vOmJ/z/Vp0Yd8aeav+dTPOS7P/GCv/MTL/C7P/GeSu1N/lU+8JT8wNP3V+kvevqyvyR/0+GnGvJN"
                + "R/sPvHUftd909J9q6D/TA2nw7/Pdn3jB3/mJF/jdn3hPpfYm/yofeEp+4On7K/mvPCLfS//07LXnPE/Xj+gTT1/ienLVE1ub3jHqiD+9flzf8OAN"
                + "mu/xpif+/1TvGHXE72j+nk/xkO/+xAv+zk+8wO/+xLsjtTf5V/nAU/IDT99fyf/8i59/8g9uefv07DNumu39kVE//18fc336eXFu02eOOuLPlOfd"
                + "qE9+8f2a7/GmJ/7/VJ856og/s/l7PsVDvvsTL/g7P/ECv/sT75mpvcm/ygeekh94+v5K/odecO7Js8/YN/31EzfP9p476vd84ITryUX3bWl666gj"
                + "fuumwfVN5x3SfI83PfH/p3rrqCN+a/P3fIqHfPcnXvB3fuIFfvcn3q2pvcm/ygeekh94+v5K/v8PMPG0eYKnAAA=";
            if(rig==1 && finish==2) return
                "H4sIAAAAAAACA4WYX4heZxHGF11LXdDIJmnxDxH0q7RELdYjL99F+21b/xRRxCIt5EKDFAmFmkI0iKVl1zTEKL1YI2h7YalVsaUUWmJZSehmvdAW"
                + "tNYWXKSoBKk3USG9U3rhvu+Zmf3NvLNs7n5knvM8M/Oe852zf547eenchVsO71+anr12tvzWuVL5X1+8Vnm6sPnrbZ4f2ern54rywVP/bHqtF57q"
                + "9RrPj2z186Mf9a4eevV3eeGv+V1e5Fd/l3e+67fzz/TIk+ZHnjivzv+NV67aOLJ6z403Ltx50/LHRz5xYWFJeLr5+J5tHka2+mGuKK8dONn0Wi88"
                + "1es1Hka2+mHbX/WuHnr1d3nhr/ldXuRXf5d36Prt/DM98qT5kSfOK/Wv/P6Tl2b0Fza/xtALW/8nL12esX9hm19jzE+4OIZ/1Ku/ywt/ze/yIr/6"
                + "u7xD12/nn+mRJ82PPHFenf/d5/dsnH3hQ7P5O166afmDI9++9lHl6Se+DJ6MbPWTuaL86ef2zqpe64Wner3Gk5GtfrLtr3pXD736u7zw1/wuL/Kr"
                + "v8s76frt/DM98qT5kSfOK/WvfPDUcde/sPk1hl7Y+i+nV938hW1+jTE/4eIY/lGv/i4v/DW/y4v86u/yTrp+O/9MjzxpfuSJ80r9Kz95+TfOX9j8"
                + "GkMvbP1/rvzF9S9s82uM+QkXx/CPevV3eeGv+V1e5Fd/l3fS9dv5Z3rkSfMjT5xX53/syJ6N89+4dbb5+L3t96PybRc/qzx97/XgYWSr33p+Kd++"
                + "9p/2/NN64aler/EwstUP2/6qd/XQq7/LC3/N7/Iiv/q7vEPXb+ef6ZEnzY88cV6p/zs/8j3n/6V/POT0xqK3eum/Mudf6zk/Y5mf1cOf+TM955/5"
                + "c/5Zfs4v+qO+88/0yJPmR544r9T/+Uefdf7zdzzn9Mait3rpvzLnX+s5P2OZn9XDn/kzPeef+XP+WX7OL/qjvvPP9MiT5keeOK/U/+jia87/7At/"
                + "c3pj0Vu99F+Z86/1nJ+xzM/q4c/8mZ7zz/w5/yw/5xf9Ud/5Z3rkSfMjT5xX56/vq/ft+8kS33+F7X23Md5fhe39e9/Tjy7x/VvY3t8b4/1duDiG"
                + "f9Srv8sLf83v8iK/+ru8Q9dv55/pkSfNjzxxXqn/yOvBfz34rwf9uuv/6c9suP6FbX6NMT/h4hj+Ua/+Lq/b/3rYv8+v/i7v0PXb+Wd65EnzI0+c"
                + "V+ev70s/v+6xJb5/Cdv7VmO8Pwnb+987zv1iie9/wvb+2Bjvj8LFMfyjXv1dXvhrfpcX+dXf5Z10/Xb+mR550vzIE+eV+lc+/PpTzl/Y/BpDL2z9"
                + "v3j8Wde/sM2vMeYnXBzDP+rV3+WFv+Z3eZFf/V3eSddv55/pkSfNjzxxXql/5fc9tub8hc2vMfTC1v+DNzzv+he2+TXG/ISLY/hHvfq7vPDX/C4v"
                + "8qu/yzvp+u38Mz3ypPmRJ86r89fvhdsujr8/+v0hbN8bjfH9IGzfPxe/fWGJ3z/C9v3UGN9PwsUx/KNe/V1e+Gt+lxf51d/lHbp+O/9MjzxpfuSJ"
                + "80r96/cA/ev3BfXG+H5g/5U5/1rP+Rnj+yn6M3+m5/wzf84/y8/5RX/Ud/6ZHnnS/MgT55X61+8B+tfvC+qN8f3A/itz/rWe8zPG91P0Z/5Mz/ln"
                + "/px/lp/zi/6o7/wzPfKk+ZEnziv1r98D9K/fF9Qb4/uB/Vfm/Gs952eM76foz/yZnvPP/Dn/LD/nF/1R3/lneuRJ8yNPnFfn/9NPXb0xt/Xv7vPz"
                + "TV/5fw+8Z0l4+uOv79/mYWSr39IrP/Lw25te64Wner3Gw8hWD3/Vu3ro1d/lhb/md3mRX/1d3qHrt/PP9MiT5keeOK/Uf+SV4L8S/FeCfsX1/7Er"
                + "H3T9C9v8GmN+wsUx/KNe/V1et/+VsH+fX/1d3qHrt/PP9MiT5keeOK/O/+9fuHrjkYffvbR24G1NX/m+fQeUp4fu2r/Nw8hWv6VXXtg80fRaLzzV"
                + "6zUeRrZ6+Kve1UOv/i4v/DW/y4v86u/yDl2/nX+mR540P/LEeXX+x47s3fjqu741e+OVU+39tfLRxVeVp9dcAZ6MbPVb76/Kr/33h02v9cJTvV7j"
                + "ychWP9n2V72rh179XV74a36XF/nV3+WddP12/pkeedL8yBPn1fkfXdy7sXhieev/Ty8t3zpXrv/rInla+Zu/W5kdemaLPzk3rfXg4lj04KZ/9fPf"
                + "md1yeFsPLo5FDzb/6/Z4f+HiGP7CU+1n9d/fNT24OEb/wk3/lfsfcP7g4lj04Kb/2b33u/7BxbHowebP+YOLY/hz/rZP9C9s/at/OA9x393+9Pq7"
                + "7U/1IU/qT33Yd7e/zD/uj/pwHnfsX/Vh393+Mv9sf/TPzh/9qQ/77va3U/+8f6kP57H5vXj8JXf/g1v9h8/90fmDi2PRg5v+9M0vu/MPLo5FDzZ/"
                + "zh9cHMOf91/th/c/uDhG/zw/X7vhD84fXByLHtz0Vz71e9c/uDgWPdj8OX9wcQx/zt/2if55/1Xm+eP+w767/en1d9sfz99u/tSHfXf7y/zj/qgP"
                + "53HH/nn/x/1zf5l/tj/6Z+eP/tSHfXf726l/3r/Uh/Noz5+FzTPu+SFsz89jvzrjfn+Fi2P8/grb8/bQXWfc74dwcYzfD2Hzv3mv9xcujuEvbM/b"
                + "Jy//wD0/hYtj9C9sz0/6g4tj/P7Svz5v2T+4OMbvB/uv1+P8wcUx/Dl/2yf6F7b+1T+ch7jvbn96/d32p/qQJ/WnPuy721/mH/dHfTiPO/av+rDv"
                + "bn+Zf7Y/+mfnj/7Uh313+9upf96/1IfzaM8f3v9ge37SH1wc4/eX568+b3n+wcUxfj84v3o9zh9cHMOf91/th/c/uDhG/zw/9flJf3BxjN9f+tfn"
                + "LfsHF8f4/WD/9XqcP7g4hj/nb/tE/7z/KvP8cf9h393+9Pq77Y/nbzd/6sO+u/1l/nF/1IfzuGP/vP/j/rm/zD/bH/2z80d/6sO+u/3t1D/vX+rD"
                + "eSyvv7y48ZaDp2Z/+sD3299vKr/5xDPK04d+BB5Gtvphrij/8rejXuuFp3q9xsPIVj9s+6ve1UOv/i4v/DW/y4v86u/yDl2/nX+mR540P/LEeaX+"
                + "la+5YtX5C5tfY+iFrf83n1h1/Qvb/BpjfsLFMfyjXv1dXvhrfpcX+dXf5R26fjv/TI88aX7kifPq/P8PlToQ54I1AAA=";
            throw new InvalidOperationException("Unknown shop control slice.");
        }
        static string ShopPartName(int rig)=>rig==0?"Machines | repair desk":"Watsons | dispensary";
        static MeshFilter ShopBatch(int rig,int finish)
        {
            var root=director.transform.Find("G | Walk-in shops");
            Need(root,"Live walk-in shop root missing.");
            var part=root.Find(ShopPartName(rig));
            Need(part && part.gameObject.activeInHierarchy,"Live shop part missing.");
            string name=ShopPartName(rig)+" / "+(finish==0?"Painted enamel":"Brushed steel");
            // The slash is part of the author's literal GameObject name.
            // Transform.Find would interpret it as a hierarchy separator.
            var matching=Array.FindAll(part.GetComponentsInChildren<MeshFilter>(true),f=>f.transform.parent==part && f.name==name);
            Need(matching.Length==1,"Missing literal SAP1 group "+name);
            var view=matching[0];
            Need(view && view.sharedMesh &&
                view.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled &&
                renderer.sharedMaterial && renderer.sharedMaterial.shader.isSupported,
                "Actual shop render batch missing: "+name);
            return view;
        }
        static Mesh ShopOriginal(int rig,int finish,Transform holder,ShopAccess shops,Material liveMaterial)
        {
            using var buffer=new MemoryStream(Convert.FromBase64String(ShopOldPacket(rig,finish)));
            using var raw=new GZipStream(buffer,CompressionMode.Decompress);
            using var reader=new BinaryReader(raw);
            int n=reader.ReadUInt16();
            Need(n>0 && n<12000,"Invalid frozen shop control span.");
            var group=new GameObject(ShopPartName(rig)+" | temporary baseline");
            group.transform.SetParent(holder,false);
            // Construct this baseline by the exact same production mesh decoder,
            // material and PNG atlas, not a hand-drawn approximation.
            Invoke(shops,"ReadMesh",reader,group.transform,liveMaterial,n);
            var match=group.GetComponentInChildren<MeshFilter>(true);
            Need(match && match.sharedMesh && raw.ReadByte()==-1,"Shipped shop group did not decode.");
            return match.sharedMesh;
        }
        static List<(Vector2,Vector2,Vector2)> ShopPlane(MeshFilter owner,Mesh mesh,int axis,int sign,float plane)
        {
            using var all=MeshUtility.AcquireReadOnlyMeshData(mesh);
            var data=all[0];
            using var vertices=new NativeArray<Vector3>(data.vertexCount,Allocator.Temp);
            data.GetVertices(vertices);
            int count=data.GetSubMesh(0).indexCount;
            using var idx=new NativeArray<int>(count,Allocator.Temp);
            data.GetIndices(idx,0);
            int u=(axis+1)%3,v=(axis+2)%3;
            var result=new List<(Vector2,Vector2,Vector2)>();
            for(int i=0;i<count;i+=3)
            {
                Vector3 a=owner.transform.TransformPoint(vertices[idx[i]]);
                Vector3 b=owner.transform.TransformPoint(vertices[idx[i+1]]);
                Vector3 c=owner.transform.TransformPoint(vertices[idx[i+2]]);
                if(Mathf.Abs(a[axis]-plane)>.000025f || Mathf.Abs(b[axis]-plane)>.000025f ||
                   Mathf.Abs(c[axis]-plane)>.000025f || Vector3.Cross(b-a,c-a)[axis]*sign<.000001f)
                    continue;
                Vector2 p=new Vector2(a[u],a[v]),q=new Vector2(b[u],b[v]),r=new Vector2(c[u],c[v]);
                result.Add(sign>0?(p,q,r):(p,r,q));
            }
            return result;
        }
        static float PlanarDet(Vector2 a,Vector2 b,Vector2 p)
            =>(b.x-a.x)*(p.y-a.y)-(b.y-a.y)*(p.x-a.x);
        static int ShopHit(List<(Vector2,Vector2,Vector2)> tris,Vector2 p)
        {
            int hits=0;
            foreach(var t in tris)
                if(PlanarDet(t.Item1,t.Item2,p)>1e-7f && PlanarDet(t.Item2,t.Item3,p)>1e-7f &&
                   PlanarDet(t.Item3,t.Item1,p)>1e-7f)hits++;
            return hits;
        }
        static void ShopMeasure(string label,int axis,int sign,float plane,Vector2 lo,Vector2 hi,
            MeshFilter a,MeshFilter b,Mesh oldA,Mesh oldB)
        {
            var original=ShopPlane(a,oldA,axis,sign,plane);
            original.AddRange(ShopPlane(b,oldB,axis,sign,plane));
            var newer=ShopPlane(a,a.sharedMesh,axis,sign,plane);
            newer.AddRange(ShopPlane(b,b.sharedMesh,axis,sign,plane));
            int oldTies=0, newTies=0;
            for(int x=0;x<18;x++)
            for(int y=0;y<14;y++)
            {
                var p=new Vector2(Mathf.Lerp(lo.x,hi.x,(x+.318f)/18),Mathf.Lerp(lo.y,hi.y,(y+.613f)/14));
                if(ShopHit(original,p)>1)oldTies++;
                if(ShopHit(newer,p)>1)newTies++;
            }
            Need(oldTies>60 && newTies==0,"Shop still has same-depth finishes: "+label+" "+oldTies+"/"+newTies);
            Debug.Log("SURFACE_SHOP_GEOMETRY PASS "+label+": prior ties "+oldTies+", repaired ties "+newTies+".");
        }
        static void ShopMatched(string file,Vector3 feet,Vector3 aim,MeshFilter a,MeshFilter b,Mesh oldA,Mesh oldB)
        {
            Mesh liveA=a.sharedMesh,liveB=b.sharedMesh;
            Need(Free(feet),"Invalid walk-in camera feet: "+feet);
            hero.Travel(feet);
            Texture2D before=null,after=null;
            try
            {
                a.sharedMesh=oldA;b.sharedMesh=oldB;
                before=Render(camera.transform.position,aim,66,SweepW,SweepH);
                a.sharedMesh=liveA;b.sharedMesh=liveB;
                after=Render(camera.transform.position,aim,66,SweepW,SweepH);
                Save(before,file+"-Before.png");Save(after,file+"-After.png");
            }
            finally
            {
                a.sharedMesh=liveA;b.sharedMesh=liveB;
                if(before)Object.DestroyImmediate(before);
                if(after)Object.DestroyImmediate(after);
            }
        }
        static void ShopSurfaceProof()
        {
            var shops=(ShopAccess)Field(director,"shops");
            Need(shops!=null && !shops.ShortcutOpen && !shops.CellReleased,"Walk-in capture expects unopened optional quests.");
            for(int rig=0;rig<2;rig++)
            {
                var a=ShopBatch(rig,0);var b=ShopBatch(rig,2);
                var holder=new GameObject("Temporary production-decoded shop comparison");
                holder.SetActive(false);holder.transform.SetParent(a.transform.parent,false);
                Mesh oldA=null,oldB=null;
                try
                {
                    oldA=ShopOriginal(rig,0,holder.transform,shops,a.GetComponent<MeshRenderer>().sharedMaterial);
                    oldB=ShopOriginal(rig,2,holder.transform,shops,b.GetComponent<MeshRenderer>().sharedMaterial);
                    if(rig==0)
                    {
                        ShopMeasure("Machines table",1,1,1.10f,new Vector2(22.318f,33.572f),new Vector2(22.681f,34.386f),a,b,oldA,oldB);
                        ShopMatched("Surface-Machines-Top",new Vector3(34,0,21.54f),
                            new Vector3(33.87f,1.10f,22.55f),a,b,oldA,oldB);
                    }
                    else
                    {
                        ShopMeasure("Watsons north cabinet",2,-1,4.94f,new Vector2(-9.38f,.24f),new Vector2(-9.16f,1.93f),a,b,oldA,oldB);
                        ShopMeasure("Watsons south cabinet",2,1,1.89f,new Vector2(-9.38f,.24f),new Vector2(-9.16f,1.93f),a,b,oldA,oldB);
                        ShopMatched("Surface-Watsons-Case",new Vector3(-8.15f,0,4.45f),
                            new Vector3(-9.28f,1.12f,4.94f),a,b,oldA,oldB);
                    }
                }
                finally
                {
                    if(oldA)Object.DestroyImmediate(oldA);
                    if(oldB)Object.DestroyImmediate(oldB);
                    Object.DestroyImmediate(holder);
                }
            }
            Need(!shops.ShortcutOpen && !shops.CellReleased && !shops.BatteryTaken,
                "Walk-in optics altered a real optional puzzle.");
            Debug.Log("SURFACE_SHOPS PASS: both shops, original atlas, matched physical lighting and decoder, zero repaired cabinet/desk depth ties.");
        }

        static void CinemaStats(StringBuilder log,int pose,Vector3 eye,Quaternion q,Color32[] a,Color32[] b,
            out int sampled,out int fixedWine,out int retiredCream,out int difference)
        {
            float sy=Mathf.Tan(33f*Mathf.Deg2Rad), sx=sy*SweepW/SweepH;
            sampled=0;fixedWine=0;retiredCream=0;difference=0;
            for(int y=0;y<SweepH;y+=2)
            for(int x=0;x<SweepW;x+=2)
            {
                Vector3 ray=q*new Vector3(((x+.5f)*2/SweepW-1)*sx,((y+.5f)*2/SweepH-1)*sy,1f);
                if(!CinemaSample(eye,ray))continue;
                sampled++;
                int i=y*SweepW+x;
                if(SurfaceWine(b[i]))fixedWine++;
                if(SurfaceWine(b[i]) && SurfaceCream(a[i]) && !SurfaceCream(b[i]))retiredCream++;
                if(Math.Abs(a[i].r-b[i].r)+Math.Abs(a[i].g-b[i].g)+Math.Abs(a[i].b-b[i].b)>28)difference++;
            }
            log.AppendLine(FormattableString.Invariant(
                $"Cinema-{pose:D2},{eye.x:F4},{eye.y:F4},{eye.z:F4},{CinemaSweep[pose].x:F4},{CinemaSweep[pose].y:F4},{sampled},{fixedWine},{retiredCream},{difference}"));
            Need(sampled>500 && fixedWine>=sampled*.40f,
                "Cinema pan did not see intact red column at angle "+pose+": "+fixedWine+"/"+sampled);
        }
        static void SweepShot(string id,Vector3 feet,Vector3 toward)
        {
            Need(Free(feet),"Invalid visible surface sweep feet "+id+" "+feet);
            hero.Travel(feet);
            Shot(id,toward);
        }
        static void SurfaceProof()
        {
            Phase("Native matched Cinema depth pan and representative three-floor coverage");
            Need(!surfaceSweepDone && Stage=="Pass" && !director.Filming && camera==Camera.main && !hero.Hidden &&
                !hero.Paused && camera.targetTexture==null && Mathf.Abs(camera.fieldOfView-66)<.02f &&
                Mathf.Abs(camera.farClipPlane-110f)<.05f,"Surface proof needs the untouched free-play lens.");
            var lamp=(Light)Field(hero,"flash");
            var bay=(LoadingBay)Field(director,"bay");
            bool wasLit=lamp.enabled,wasBelow=bay.InBasement;
            float intensity=lamp.intensity,range=lamp.range,near=camera.nearClipPlane,aspect=camera.aspect;
            LightShadows shadows=lamp.shadows;
            Vector3 feet=Here,localEye=camera.transform.localPosition;
            Quaternion heading=hero.transform.rotation,localView=camera.transform.localRotation;
            Mesh before0=null,before1=null,after0=null,after1=null;
            MeshFilter wall=null,frame=null;
            try
            {
                // Freeze moving world for all frames, not the lamp or lens.
                Invoke(director,"Pause",true);
                // The camera-mounted pause menu now covers the measured column.
                // Keep the simulation frozen, but sample geometry without menu pixels.
                var overlay=Field(director,"pauseScreen");
                var panel=(GameObject)Field(overlay,"host");
                Need(hero.Paused && ghost.Paused && panel.activeInHierarchy,"Missing live hold for depth proof.");
                Invoke(overlay,"Hide");
                Need(hero.Paused && ghost.Paused && !panel.activeSelf,"Pause obscures surface proof.");
                lamp.enabled=true;
                wall=SurfaceBatch(director.transform,SurfacePacketName(0));
                frame=SurfaceBatch(director.transform,SurfacePacketName(1));
                var accent=SurfaceBatch(director.transform,"Cinema oxblood");
                after0=wall.sharedMesh;after1=frame.sharedMesh;
                before0=SurfaceOldMesh(0);before1=SurfaceOldMesh(1);
                CinemaGeometry(accent,wall,frame,before0,before1);
                Need(Free(CinemaEyeFeet),"Calibrated Cinema eye is not a valid player position.");
                hero.Travel(CinemaEyeFeet);
                Vector3 eye=camera.transform.position;
                var log=new StringBuilder("pose,eye_x,eye_y,eye_z,yaw,pitch_down,inside,repaired_wine,repaired_cream_to_wine,changed\n");
                int retired=0,changed=0;
                for(int i=0;i<CinemaSweep.Length;i++)
                {
                    var angle=CinemaSweep[i];
                    var q=Quaternion.Euler(angle.y,angle.x,0);
                    Vector3 aim=eye+q*Vector3.forward;
                    Texture2D before=null,after=null;
                    try
                    {
                        wall.sharedMesh=before0; frame.sharedMesh=before1;
                        before=Render(eye,aim,66,SweepW,SweepH);
                        wall.sharedMesh=after0; frame.sharedMesh=after1;
                        after=Render(eye,aim,66,SweepW,SweepH);
                        CinemaStats(log,i,eye,q,before.GetPixels32(),after.GetPixels32(),out _,out _,out int removed,out int changedPixels);
                        retired+=removed; changed+=changedPixels;
                        if(i==1 || i==2 || i==4)
                        {
                            Save(before,$"Surface-Cinema-{i:D2}-Before.png");
                            Save(after,$"Surface-Cinema-{i:D2}-After.png");
                        }
                    }
                    finally
                    {
                        wall.sharedMesh=after0; frame.sharedMesh=after1;
                        if(before) Object.DestroyImmediate(before);
                        if(after) Object.DestroyImmediate(after);
                    }
                }
                File.WriteAllText(Path.Combine(Dir,"Surface-Cinema-Pan.csv"),log.ToString());
                Debug.Log($"SURFACE_RENDER {(retired>=24?"REPRODUCED":"DEPTH-ONLY")}: {retired} cream-to-wine, {changed} changed samples, same {SystemInfo.graphicsDeviceType} {SystemInfo.graphicsDeviceName}.");
                ShopSurfaceProof();
                SweepShot("Surface-Style-Tech",new Vector3(26.71f,0,19.66f),new Vector3(30,2.04f,20));
                SweepShot("Surface-Central-Jamb",new Vector3(1.75f,0,11.45f),new Vector3(3.2f,1.52f,12.57f));
                SweepShot("Surface-Concourse",new Vector3(-2.75f,0,17.37f),new Vector3(0,1.32f,24.02f));
                SweepShot("Surface-Upper",new Vector3(-2.8f,4,29.47f),new Vector3(-1.5f,4.75f,33.7f));
                SweepShot("Surface-Upper-Soffit",new Vector3(0,4,37.10f),new Vector3(0,6.50f,38.13f));
                SweepShot("Surface-Lift",new Vector3(11,0,15.75f),new Vector3(11,1.8f,12.62f));
                bay.InBasement=true;
                SweepShot("Surface-Loading",new Vector3(0,-6,14),new Vector3(-2.83f,-4.78f,31.25f));
                bay.Breached=true;
                bay.Tick(1.1f,false);
                Physics.SyncTransforms();
                SweepShot("Surface-Basement-Stair",new Vector3(-4.75f,-6,15),new Vector3(-5,-5.45f,13.2f));
                Need(lamp.enabled && lamp.intensity==intensity && lamp.range==range && lamp.shadows==shadows &&
                    camera.nearClipPlane==near && Mathf.Abs(camera.farClipPlane-110)<.05f,
                    "Surface checks changed optics.");
                surfaceSweepDone=true;
            }
            finally
            {
                if(wall && after0)wall.sharedMesh=after0;
                if(frame && after1)frame.sharedMesh=after1;
                if(before0)Object.DestroyImmediate(before0);
                if(before1)Object.DestroyImmediate(before1);
                bay.InBasement=wasBelow;
                hero.Travel(feet);
                hero.transform.rotation=heading;
                camera.transform.localPosition=localEye;
                camera.transform.localRotation=localView;
                camera.aspect=aspect;camera.fieldOfView=66;
                lamp.enabled=wasLit;
                Invoke(director,"Pause",false);
                Physics.SyncTransforms();
            }
            Need(surfaceSweepDone && Stage=="Pass" && !hero.Paused && !director.InBasement && !ghost.CanSeePlayer &&
                !hero.Hidden && Vector3.Distance(Here,feet)<.002f,"Surface fixture leaked into gameplay.");
            Debug.Log("SURFACE_SWEEP PASS: seven native matched Cinema views plus eight representative ground, L2, and B1 sights; original play state restored.");
        }
    }
}
