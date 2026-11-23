import math, re, numpy as np

def quat_mult(q1, q2):
    x1, y1, z1, w1 = q1
    x2, y2, z2, w2 = q2
    return (
        w1*x2 + x1*w2 + y1*z2 - z1*y2,
        w1*y2 - x1*z2 + y1*w2 + z1*x2,
        w1*z2 + x1*y2 - y1*x2 + z1*w2,
        w1*w2 - x1*x2 - y1*y2 - z1*z2
    )

def decompose_yaw(q):
    x, y, z, w = q
    norm_y = math.sqrt(y*y + w*w)
    if norm_y > 1e-6:
        q_yaw = (0.0, y / norm_y, 0.0, w / norm_y)
    else:
        q_yaw = (0.0, 0.0, 0.0, 1.0)
    qy_inv = (0.0, -q_yaw[1], 0.0, q_yaw[3])
    q_swing = quat_mult(q, qy_inv)
    return q_yaw, q_swing

def parse_anim(filepath):
    with open(filepath, 'r', encoding='utf-8') as f:
        content = f.read()
    blocks = content.split('  - serializedVersion: 2\n    curve:\n')
    header = blocks[0]
    curves = {}
    other_blocks = []
    for b in blocks[1:]:
        m_attr = re.search(r'attribute: ([^\n\r]+)', b)
        if m_attr:
            attr = m_attr.group(1).strip()
            times = [float(x) for x in re.findall(r'time: ([\d\.-]+)', b)]
            values = [float(x) for x in re.findall(r'value: ([\d\.-]+)', b)]
            curves[attr] = (times, values, b)
        else:
            other_blocks.append(b)
    return header, curves

def make_constant_curve_block(attr, val, end_time):
    return f"""      serializedVersion: 2
      m_Curve:
      - serializedVersion: 3
        time: 0
        value: {val:.8f}
        inSlope: 0
        outSlope: 0
        tangentMode: 0
        weightedMode: 0
        inWeight: 0.33333334
        outWeight: 0.33333334
      - serializedVersion: 3
        time: {end_time:.7f}
        value: {val:.8f}
        inSlope: 0
        outSlope: 0
        tangentMode: 0
        weightedMode: 0
        inWeight: 0.33333334
        outWeight: 0.33333334
      m_PreInfinity: 2
      m_PostInfinity: 2
      m_RotationOrder: 4
    attribute: {attr}
    path: 
    classID: 95
    script: {{fileID: 0}}
    flags: 0
"""

def make_sampled_curve_block(attr, times, values):
    lines = [
        "      serializedVersion: 2",
        "      m_Curve:"
    ]
    n = len(times)
    for i in range(n):
        t = times[i]
        v = values[i]
        if i == 0:
            slope = (values[1] - values[0]) / (times[1] - times[0]) if n > 1 else 0
        elif i == n - 1:
            slope = (values[-1] - values[-2]) / (times[-1] - times[-2]) if n > 1 else 0
        else:
            dt = times[i+1] - times[i-1]
            slope = (values[i+1] - values[i-1]) / dt if dt > 1e-6 else 0
        
        lines.append("      - serializedVersion: 3")
        lines.append(f"        time: {t:.7f}")
        lines.append(f"        value: {v:.8f}")
        lines.append(f"        inSlope: {slope:.8f}")
        lines.append(f"        outSlope: {slope:.8f}")
        lines.append("        tangentMode: 0")
        lines.append("        weightedMode: 0")
        lines.append("        inWeight: 0.33333334")
        lines.append("        outWeight: 0.33333334")
    
    lines.append("      m_PreInfinity: 2")
    lines.append("      m_PostInfinity: 2")
    lines.append("      m_RotationOrder: 4")
    lines.append(f"    attribute: {attr}")
    lines.append("    path: ")
    lines.append("    classID: 95")
    lines.append("    script: {fileID: 0}")
    lines.append("    flags: 0\n")
    return "\n".join(lines)

print('Functions defined successfully')
